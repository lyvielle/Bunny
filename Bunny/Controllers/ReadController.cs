using Bunny.Shared.Models;
using BunnySrv.Factories;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReadController(ILogger<ReadController> logger) : ControllerBase {
        private readonly ILogger<ReadController> _Logger = logger;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken) {
            try {
                if(authToken != Constants.UserKey) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                using MediaFileResolver mediaResolver = new();

                List<MediaDescriptor> clearNames = [];
                foreach(string filePath in Directory.GetFiles(Constants.MediaBasePath)) {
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
                _Logger.LogError(ex, "Unable to list files");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
