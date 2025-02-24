using Bunny.Shared;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DownloadController(ILogger<DownloadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<DownloadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public async Task<ActionResult> Get([FromHeader(Name = HeaderNames.FileName)] string fileName) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                using MediaFileResolver mediaResolver = new();
                string filePath = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(fileName));

                if(!System.IO.File.Exists(filePath)) {
                    return BadRequest();
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(fileName);
                if(file == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                using FileStream baseReadStream = System.IO.File.OpenRead(filePath);

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                using ICryptoTransform decryptor = aes.CreateDecryptor();
                using CryptoStream readStream = new(baseReadStream, decryptor, CryptoStreamMode.Read);

                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "application/octet-stream";
                Response.Headers.TryAdd("Content-Length", file.FileSize.ToString());
                Response.Headers.TryAdd("Content-Disposition", $"attachment; filename={fileName}");
                Response.Headers.TryAdd("File-Size", file.FileSize.ToString());
                Response.Headers.TryAdd("File-Name", file.FileName);

                _Logger.LogInformation("User '{username}' downloading '{fileName}' from '{ipAddress}'", authSession.User.Username, file.FileName, authSession.SourceAddress);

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