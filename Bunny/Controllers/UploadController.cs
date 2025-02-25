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
            string tmpPath = string.Empty;
            string mediaPath = string.Empty;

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
                    fileName = contentDisposition.FileName.ToString();
                }

                if(string.IsNullOrEmpty(fileName)) {
                    return BadRequest(new { Reason = "No filename defined in multipart section" });
                }

                if(!long.TryParse(fileSizeStr, out long fileSize)) {
                    return BadRequest(new { Reason = "Cannot parse File-Size header value" });
                }

                MediaFileResolver.EnsurePathExists(Constants.TmpBasePath);

                using MediaFileResolver mediaResolver = new();
                string encryptedName = mediaResolver.GetEncryptedFileName(fileName);

                tmpPath = Path.Combine(Constants.TmpBasePath, encryptedName);
                mediaPath = Path.Combine(Constants.MediaBasePath, encryptedName);

                if(System.IO.File.Exists(mediaPath)) {
                    return BadRequest(new { Reason = "A file with the same name is already uploaded!" });
                }

                _Logger.LogInformation("User '{username}' is uploading file '{fileName}' (size: {fileSize} bytes)", authSession.User.Username, fileName, fileSizeStr);

                using FileStream baseWriteStream = System.IO.File.Create(tmpPath);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform encryptor = aes.CreateEncryptor();
                using CryptoStream writeStream = new(baseWriteStream, encryptor, CryptoStreamMode.Write);

                byte[] buffer = new byte[81920]; // 80KB buffer
                int bytesRead;
                while((bytesRead = await section.Body.ReadAsync(buffer)) > 0) {
                    await writeStream.WriteAsync(buffer.AsMemory(0, bytesRead));
                }
                
                //await section.Body.CopyToAsync(writeStream);
                await writeStream.FlushFinalBlockAsync();
                writeStream.Clear();

                System.IO.File.Move(tmpPath, mediaPath);
                 
                BunnyConfig config = BunnyConfig.Load();
                config.DeleteFile(fileName); // Make sure file is not in config (legacy cfg data)
                config.AddFile(new BunnyFile() {
                    FileName = fileName,
                    FileSize = fileSize,
                    UploadTime = DateTime.Now,
                    UploaderLastKnownName = authSession.User.Username,
                    UploaderUID = authSession.User.UserID
                });
                config.Save();

                _Logger.LogInformation("User '{username}' finished uploading file '{fileName}' (size: {fileSize} bytes)", authSession.User.Username, fileName, fileSizeStr);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to upload file");

                if(System.IO.File.Exists(tmpPath)) {
                    System.IO.File.Delete(tmpPath);
                }

                if(System.IO.File.Exists(mediaPath)) {
                    System.IO.File.Delete(mediaPath);
                }

                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}