using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class UnpublishController(ILogger<UnpublishController> logger) : ControllerBase {
        private readonly ILogger<UnpublishController> _Logger = logger;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken, [FromHeader(Name = "File-Name")] string fileName) {
            try {
                if(authToken != Constants.UserKey) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(fileName);
                if(file == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(config.DeleteAccessDescriptor(fileName)) {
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