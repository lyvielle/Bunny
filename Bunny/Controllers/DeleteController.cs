using Bunny.Shared;
using BunnySrv.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeleteController(ILogger<DeleteController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<DeleteController> _Logger = logger;
        private readonly SecureSessionController _SecureSessionController = sessionController;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = HeaderNames.FileName)] string fileName) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SecureSessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                using MediaFileResolver mediaResolver = new();
                string filePath = Path.Combine(AppConfig.MediaBasePath, mediaResolver.GetEncryptedFileName(fileName));

                if(!System.IO.File.Exists(filePath)) {
                    return BadRequest();
                }

                _Logger.LogInformation("User '{username}' deleting file '{fileName}' from '{ipAddress}'", authSession.User.Username, fileName, authSession.SourceAddress);

                BunnyConfig config = BunnyConfig.Load();
                config.DeleteFile(fileName);
                config.DeleteAccessDescriptor(fileName);
                config.Save();

                System.IO.File.Delete(filePath);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to list files");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
