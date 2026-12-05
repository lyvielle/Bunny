using Bunny.Shared;
using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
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

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.FindFile(fileName);
                if(file == null || !System.IO.File.Exists(file.StoragePath)) {
                    return BadRequest();
                }

                _Logger.LogInformation("User '{username}' deleting file '{fileName}' from '{ipAddress}'", authSession.User.Username, file.FileName, authSession.SourceAddress);

                DeleteStoredFile(config, file);
                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to delete file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>Removes the config entries first, then the data, so the list never shows a file without data.</summary>
        public static void DeleteStoredFile(BunnyConfig config, BunnyFile file) {
            string storagePath = file.StoragePath;

            config.DeleteFile(file.FileName);
            config.DeleteAccessDescriptor(file.FileName);
            config.Save();

            System.IO.File.Delete(storagePath);
        }
    }
}
