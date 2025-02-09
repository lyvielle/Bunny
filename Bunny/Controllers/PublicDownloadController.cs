using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("file")]
    public class PublicDownloadController(ILogger<PublicDownloadController> logger) : ControllerBase {
        private readonly ILogger<PublicDownloadController> _Logger = logger;
        private const int BlockSize = 16; // AES block size in bytes
        private const int SkipBufferSize = 400000; // 4Mb

        [ApiExplorerSettings(IgnoreApi = true)]
        [NonAction]
        public string GetIpAddress() {
            string ipAddress = string.Empty;
            if(Request.Headers.TryGetValue("X-Real-IP", out var values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                return ipAddress;
            }

            if(Request.Headers.TryGetValue("X-Forwarded-For", out values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                string[] parts = ipAddress.Split(',');
                if(parts.Length > 0) {
                    ipAddress = parts[0];
                }

                return ipAddress;
            }

            return Request?.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "User (IP N/A)";
        }

        [HttpGet("preview/{fileName}")]
        public async Task<IActionResult> GetPreview(string fileName) {
            try {
                if(!TryGetAccessDescriptor(fileName, isAccessId: false, out BunnyAccessDescriptor? accessDescriptor, out string? physicalFilePath, out ActionResult? errorResult)
                    || accessDescriptor == null || accessDescriptor.File == null || string.IsNullOrWhiteSpace(physicalFilePath)) {
                    return errorResult ?? StatusCode(StatusCodes.Status500InternalServerError);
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
                    Response.Headers.Append("Content-Range", $"bytes {start}-{end}/{totalLength}");
                    Response.Headers.Append("Accept-Ranges", "bytes");

                    await readStream.CopyToAsync(Response.Body, contentLength);
                } else {
                    Response.StatusCode = StatusCodes.Status200OK;
                    Response.ContentType = mimeType;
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

                _Logger.Log(LogLevel.Information, "{ipAddress} is downloading {fileName} from public link", GetIpAddress(), accessDescriptor.FileName);

                using FileStream baseReadStream = System.IO.File.OpenRead(physicalFilePath!);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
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