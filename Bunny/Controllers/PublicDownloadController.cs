using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("file")]
    public class PublicDownloadController(ILogger<PublicDownloadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<PublicDownloadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        private const int BlockSize = 16; // AES block size in bytes
        private const int SkipBufferSize = 400000; // 4Mb

        [HttpGet("preview/id/{id}")]
        public async Task<IActionResult> GetPreviewById(string id) {
            try {
                if(!TryGetAccessDescriptor(id, isAccessId: true, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult)
                    || accessDescriptor == null || accessDescriptor.File == null || string.IsNullOrWhiteSpace(physicalFilePath)) {
                    return errorResult ?? StatusCode(StatusCodes.Status500InternalServerError);
                }
                return await GetPreview(accessDescriptor.FileName);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to serve preview of file '{id}'", id);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("preview/{fileName}")]
        public async Task<IActionResult> GetPreview(string fileName) {
            try {
                if(!TryGetAccessDescriptor(fileName, isAccessId: false, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult)
                    || accessDescriptor == null || accessDescriptor.File == null || string.IsNullOrWhiteSpace(physicalFilePath)) {
                    return errorResult ?? StatusCode(StatusCodes.Status500InternalServerError);
                }

                if(accessDescriptor.IsPasswordProtected) {
                    return BadRequest(new { Reason = "Requested file is password protected" });
                }

                string mimeType = MimeMapper.GetMimeType(Path.GetExtension(fileName) ?? string.Empty);
                if(!accessDescriptor.ServeMediaMimeType || (!mimeType.StartsWith("image") && !mimeType.StartsWith("video"))) {
                    return BadRequest(new { Reason = "Requested file does not support previewing" });
                }

                using FileStream baseReadStream = System.IO.File.OpenRead(physicalFilePath);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                int totalLength = (int)accessDescriptor.File.FileSize;

                if(Request.Headers.TryGetValue("Range", out var value) && mimeType.StartsWith("video")) {
                    string rangeHeader = value.ToString();
                    string[] range = rangeHeader.Replace("bytes=", "").Split('-');

                    int start = string.IsNullOrEmpty(range[0]) ? 0 : Convert.ToInt32(range[0]);
                    int end = string.IsNullOrEmpty(range[1]) ? totalLength - 1 : Convert.ToInt32(range[1]);

                    if(start >= totalLength || end >= totalLength) {
                        return StatusCode(StatusCodes.Status416RequestedRangeNotSatisfiable);
                    }

                    int alignedStart = start / BlockSize * BlockSize;
                    int contentLength = end - start + 1;

                    baseReadStream.Seek(alignedStart, SeekOrigin.Begin);
 
                    int skipBytes = start - alignedStart;
                    if(skipBytes > 0) {
                        int iterations = (int)Math.Ceiling((double)skipBytes / SkipBufferSize);
                        for(int i = 0; i < iterations; i++) {
                            byte[] skipBuffer = new byte[SkipBufferSize];
                            int bytesRead = await readStream.ReadAsync(skipBuffer.AsMemory(0, SkipBufferSize));
                            if(bytesRead == 0) {
                                break;
                            }
                        }
                    }

                    Response.StatusCode = StatusCodes.Status206PartialContent;
                    Response.ContentType = mimeType;
                    Response.Headers.TryAdd("Content-Length", totalLength.ToString());
                    Response.Headers.Append("Content-Range", $"bytes {start}-{end}/{totalLength}");
                    Response.Headers.Append("Accept-Ranges", "bytes");

                    await readStream.CopyToAsync(Response.Body, contentLength);
                } else {
                    Response.StatusCode = StatusCodes.Status200OK;
                    Response.ContentType = mimeType;
                    Response.Headers.TryAdd("Content-Length", accessDescriptor.File.FileSize.ToString());
                    Response.Headers.Append("Accept-Ranges", "bytes");

                    await readStream.CopyToAsync(Response.Body);
                }

                return new EmptyResult();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to serve preview of file '{fileName}'", fileName);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("download")]
        public async Task<ActionResult> GetDownload([FromQuery(Name = "id")] string accessId) {
            try {
                if(!TryGetAccessDescriptor(accessId, isAccessId: true, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult) 
                    || accessDescriptor == null || accessDescriptor.File == null || string.IsNullOrWhiteSpace(physicalFilePath)) {
                    return errorResult ?? StatusCode(StatusCodes.Status500InternalServerError);
                }

                if(accessDescriptor.IsPasswordProtected) {
                    return BadRequest(new { Reason = "Requested file is password protected" });
                }

                _Logger.Log(LogLevel.Information, "{ipAddress} is downloading {fileName} from public link", Request.GetIpAddress() ?? "N/A", accessDescriptor.FileName);

                using FileStream baseReadStream = System.IO.File.OpenRead(physicalFilePath!);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
                Response.Headers.TryAdd("Content-Length", accessDescriptor.File.FileSize.ToString());
                Response.Headers.TryAdd("Content-Disposition", $"attachment; filename={accessDescriptor.FileName}");
                Response.Headers.TryAdd("File-Size", accessDescriptor.File!.FileSize.ToString());
                Response.Headers.TryAdd("File-Name", accessDescriptor.File!.FileName);

                await readStream.CopyToAsync(Response.Body);
                await Response.CompleteAsync();

                return new EmptyResult();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("protected/download")]
        public async Task<ActionResult> GetProtectedDownload([FromQuery(Name = "id")] string accessId) {
            try {
                string? sourceAddress = Request.GetIpAddress();
                if(string.IsNullOrWhiteSpace(sourceAddress)) {
                    return StatusCode(StatusCodes.Status500InternalServerError, new { Reason = "Unable to detect source address" });
                }

                string? sessionid = Request.Cookies[Constants.CookieSecureDownloadSessionId];
                if(string.IsNullOrWhiteSpace(sessionid)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Invalid session id" });
                }

                SecureSession<ProtectedDownloadSessionContext>? session = _SessionController.GetSession<ProtectedDownloadSessionContext>(sessionid);
                if(session == null) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Invalid session id" });
                }

                if(!TryGetAccessDescriptor(accessId, isAccessId: true, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult)
                    || accessDescriptor == null || accessDescriptor.File == null || string.IsNullOrWhiteSpace(physicalFilePath)) {
                    return errorResult ?? StatusCode(StatusCodes.Status500InternalServerError);
                }

                if(session.GetValue().MediaAccessId != accessId) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Session id does not allow for download of " + accessId });
                }

                if(session.GetValue().SourceAddress != sourceAddress) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Session source address does not match up with current address" });
                }

                _Logger.Log(LogLevel.Information, "{ipAddress} is downloading secure file {fileName} from public link, session validated", sourceAddress, accessDescriptor.FileName);

                using FileStream baseReadStream = System.IO.File.OpenRead(physicalFilePath!);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.Cookies.Delete(Constants.CookieSecureDownloadSessionId);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
                Response.Headers.TryAdd("Content-Length", accessDescriptor.File.FileSize.ToString());
                Response.Headers.TryAdd("Content-Disposition", $"attachment; filename={accessDescriptor.FileName}");
                Response.Headers.TryAdd("File-Size", accessDescriptor.File!.FileSize.ToString());
                Response.Headers.TryAdd("File-Name", accessDescriptor.File!.FileName);

                await readStream.CopyToAsync(Response.Body);
                await Response.CompleteAsync();

                return new EmptyResult();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download protected file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [NonAction]
        private bool TryGetAccessDescriptor(string searchText, bool isAccessId, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult) {
            errorResult = null;
            physicalFilePath = null;

            BunnyConfig config = BunnyConfig.Load();
            accessDescriptor = isAccessId
                ? config.GetAccessDescriptorByAccessId(searchText)
                : config.GetAccessDescriptorByFileName(searchText);

            if(accessDescriptor == null) {
                errorResult = BadRequest(new { Reason = "File not found" });
                return false;
            }

            if(accessDescriptor.File == null) {
                config.DeleteAccessDescriptor(accessDescriptor);
                config.Save();

                errorResult = BadRequest(new { Reason = "File not found" });
                return false;
            }

            if(accessDescriptor.IsExpired) {
                config.DeleteAccessDescriptor(accessDescriptor);
                config.Save();

                errorResult = BadRequest(new { Reason = "Public file link has expired" });
                return false;
            }

            using MediaFileResolver mediaResolver = new();
            physicalFilePath = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(accessDescriptor.FileName));

            if(!System.IO.File.Exists(physicalFilePath)) {
                config.DeleteAccessDescriptor(accessDescriptor);
                config.Save();

                errorResult = BadRequest(new { Reason = "File not found" });
                return false;
            }

            return true;
        }
    }
}