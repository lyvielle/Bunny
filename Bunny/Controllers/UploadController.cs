using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController(ILogger<UploadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<UploadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpPost]
        [DisableFormValueModelBinding]
        [RequestSizeLimit(214_748_364_800)]
        [RequestFormLimits(MultipartBodyLengthLimit = 214_748_364_800, ValueLengthLimit = int.MaxValue)]
        public async Task<IActionResult> Post([FromHeader(Name = "File-Size")] string fileSizeStr) {
            // Unique per upload, so concurrent uploads never touch each other's files
            string storageName = RandomNumberGenerator.GetBytes(16).ByteArrayToString();
            string tmpPath = Path.Combine(AppConfig.TmpBasePath, storageName);
            string mediaPath = Path.Combine(AppConfig.MediaBasePath, storageName);
            bool committed = false;

            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                if(!MultipartRequestHelper.IsMultipartContentType(Request.ContentType)) {
                    return BadRequest(new { Reason = "Not a multipart request" });
                }

                string boundary = MultipartRequestHelper.GetBoundary(MediaTypeHeaderValue.Parse(Request.ContentType));
                MultipartReader reader = new(boundary, Request.Body);

                MultipartSection? section = await reader.ReadNextSectionAsync();
                if(section == null) {
                    return BadRequest(new { Reason = "No sections in multipart defined" });
                }

                if(!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out ContentDispositionHeaderValue? contentDisposition)) {
                    return BadRequest(new { Reason = "No content disposition in multipart defined" });
                }

                string? fileName = contentDisposition.FileNameStar.ToString();
                if(string.IsNullOrEmpty(fileName)) {
                    fileName = HeaderUtilities.RemoveQuotes(contentDisposition.FileName).ToString();
                }

                if(string.IsNullOrEmpty(fileName)) {
                    return BadRequest(new { Reason = "No filename defined in multipart section" });
                }

                // Some clients send a full path; only the name is kept
                fileName = fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..];
                if(!BunnyFile.ValidateFileName(fileName, out string nameError)) {
                    return BadRequest(new { Reason = nameError });
                }

                if(!long.TryParse(fileSizeStr, out long fileSize)) {
                    return BadRequest(new { Reason = "Cannot parse File-Size header value" });
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? existingFile = config.GetFile(fileName);
                if(existingFile != null) {
                    if(System.IO.File.Exists(existingFile.StoragePath)) {
                        return BadRequest(new { Reason = "A file with the same name is already uploaded!" });
                    }

                    config.DeleteFile(fileName); // Entry without data, left over from an old failure
                }

                _Logger.LogInformation("User '{username}' is uploading file '{fileName}' (size: {fileSize} bytes)", authSession.User.Username, fileName, fileSizeStr);

                MediaFileResolver.EnsurePathExists(AppConfig.TmpBasePath);
                MediaFileResolver.EnsurePathExists(AppConfig.MediaBasePath);

                long bytesWritten = 0;
                await using(FileStream baseWriteStream = System.IO.File.Create(tmpPath)) {
                    using Aes aes = AesFactory.Create(AppConfig.MediaKey, RandomNumberGenerator.GetBytes(16));
                    await baseWriteStream.WriteAsync(aes.IV);

                    using ICryptoTransform encryptor = aes.CreateEncryptor();
                    await using CryptoStream writeStream = new(baseWriteStream, encryptor, CryptoStreamMode.Write, leaveOpen: true);

                    byte[] buffer = new byte[81920]; // 80KB buffer
                    int bytesRead;
                    while((bytesRead = await section.Body.ReadAsync(buffer)) > 0) {
                        await writeStream.WriteAsync(buffer.AsMemory(0, bytesRead));
                        bytesWritten += bytesRead;
                    }

                    await writeStream.FlushFinalBlockAsync();
                    baseWriteStream.Flush(flushToDisk: true);
                }

                if(bytesWritten != fileSize) {
                    _Logger.LogWarning("Upload of '{fileName}' by '{username}' ended after {bytesWritten} of {fileSize} bytes, discarding it", fileName, authSession.User.Username, bytesWritten, fileSize);
                    return BadRequest(new { Reason = $"Upload incomplete: received {bytesWritten} of {fileSize} bytes" });
                }

                System.IO.File.Move(tmpPath, mediaPath);

                try {
                    config.AddFile(new BunnyFile() {
                        FileName = fileName,
                        FileSize = bytesWritten,
                        UploadTime = DateTime.Now,
                        UploaderLastKnownName = authSession.User.Username,
                        UploaderUID = authSession.User.UserID,
                        StorageName = storageName,
                        KeyVersion = BunnyFile.KeyVersionMediaKey
                    });
                } catch(Exception) {
                    return BadRequest(new { Reason = "A file with the same name is already uploaded!" });
                }

                committed = true;
                config.Save();

                _Logger.LogInformation("User '{username}' finished uploading file '{fileName}' (size: {fileSize} bytes)", authSession.User.Username, fileName, bytesWritten);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to upload file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            } finally {
                System.IO.File.Delete(tmpPath);
                if(!committed) {
                    System.IO.File.Delete(mediaPath);
                }
            }
        }
    }
}
