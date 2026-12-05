using Bunny.Shared;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class UnpublishController(ILogger<UnpublishController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<UnpublishController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = HeaderNames.FileName)] string fileName) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.FindFile(fileName);
                if(file == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                _Logger.LogInformation("User '{username}' unpublishes file '{fileName}'", authSession.User.Username, file.FileName);

                if(config.DeleteAccessDescriptor(file.FileName)) {
                    config.Save();
                }

                return Ok(MediaDescriptorFactory.Create(file));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to unpublish file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}