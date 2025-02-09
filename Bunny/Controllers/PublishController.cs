using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class PublishController(ILogger<PublishController> logger) : ControllerBase {
        public ILogger<PublishController> _Logger = logger;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken, [FromHeader(Name = "Publish-Info")] PublishInfo publishInfo) {
            try {
                if(authToken != Constants.UserKey) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                publishInfo = JsonSerializer.Deserialize<PublishInfo>(Request.Headers["Publish-Info"][0]!)!;

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(publishInfo.FileName);

                if(file == null) {
                    return BadRequest(new { Reason = "Invalid file name provided" });
                }

                BunnyAccessDescriptor accessDescriptor = BunnyAccessDescriptor.Create(publishInfo.FileName, publishInfo.AccessEndTime, publishInfo.ServeMimeType);

                BunnyAccessDescriptor? oldAccessDescriptor = config.GetAccessDescriptorByFileName(publishInfo.FileName);
                if(oldAccessDescriptor != null) {
                    accessDescriptor.AccessStartTime = oldAccessDescriptor.AccessStartTime;
                    accessDescriptor.AccessId = accessDescriptor.AccessId;
                    config.ReplaceAccessDescriptor(oldAccessDescriptor.FileName, accessDescriptor);
                } else {
                    config.AddAccessDescriptor(accessDescriptor);
                }

                config.Save();

                return Ok(MediaInfo.Create(file, accessDescriptor));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to publish file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}