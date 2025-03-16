using Bunny.Shared.Models;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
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

                using MediaFileResolver mediaResolver = new();

                List<MediaDescriptor> clearNames = [];
                foreach(string filePath in Directory.GetFiles(AppConfig.MediaBasePath)) {
                    try {
                        string fileName = mediaResolver.ResolveEncryptedFileName(filePath);
                        
                        BunnyConfig config = BunnyConfig.Load();
                        BunnyFile? file = config.GetFile(fileName);
                        if(file == null) {
                            continue;
                        }

                        BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByFileName(file.FileName);

                        clearNames.Add(MediaDescriptorFactory.Create(file, accessDescriptor));
                    } catch(Exception ex) {
                        _Logger.LogWarning(ex, "Cannot resolve file name '{filePath}'", filePath);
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
