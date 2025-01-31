using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("file")]
    public class PublicDownloadController(ILogger<PublicDownloadController> logger) : ControllerBase {
        private readonly ILogger<PublicDownloadController> _Logger = logger;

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

        [HttpGet("download")]
        public async Task<ActionResult> GetDownload([FromQuery(Name = "id")] string accessId) {
            try {

                BunnyConfig config = BunnyConfig.Load();
                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByAccessId(accessId);

                if(accessDescriptor == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "Public file link has expired" });
                }

                using MediaFileResolver mediaResolver = new();
                string filePath = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(accessDescriptor.FileName));

                if(!System.IO.File.Exists(filePath)) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                _Logger.Log(LogLevel.Information, "{ipAddress} is downloading {fileName} from public link", GetIpAddress(), accessDescriptor.FileName);

                using FileStream baseReadStream = System.IO.File.OpenRead(filePath);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
                Response.Headers.TryAdd("Content-Disposition", $"attachment; filename={accessDescriptor.FileName}");
                Response.Headers.TryAdd("File-Size", accessDescriptor.File.FileSize.ToString());
                Response.Headers.TryAdd("File-Name", accessDescriptor.File.FileName);

                await readStream.CopyToAsync(Response.Body);
                await Response.CompleteAsync();

                return new EmptyResult();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}