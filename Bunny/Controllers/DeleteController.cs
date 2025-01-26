using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DeleteController(ILogger<DeleteController> logger) : ControllerBase {
        private readonly ILogger<DeleteController> _Logger = logger;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken, [FromHeader(Name = "File-Name")] string fileName) {
            try {
                if(authToken != Constants.UserKey) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                using MediaFileResolver mediaResolver = new();
                string filePath = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(fileName));

                if(!System.IO.File.Exists(filePath)) {
                    return BadRequest();
                }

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
