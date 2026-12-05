using Bunny.Shared.Models;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class ReadController(ILogger<ReadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<ReadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public ActionResult Get() {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                _Logger.LogInformation("User '{username}' reading file list from '{ipAddress}'", authSession.User.Username, authSession.SourceAddress);

                BunnyConfig config = BunnyConfig.Load();

                List<MediaDescriptor> clearNames = [];
                foreach(BunnyFile file in config.GetFiles()) {
                    try {
                        if(!System.IO.File.Exists(file.StoragePath)) {
                            continue;
                        }

                        clearNames.Add(MediaDescriptorFactory.Create(file, config.GetAccessDescriptorByFileName(file.FileName)));
                    } catch(Exception ex) {
                        _Logger.LogWarning(ex, "Cannot list file '{fileName}'", file.FileName);
                    }
                }

                return Ok(clearNames);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to read file list");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
