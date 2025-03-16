using Bunny.Shared;
using Bunny.Shared.Requests;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PublishController(ILogger<PublishController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<PublishController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = HeaderNames.ContentNames.PublishContent)] PublishInfoContent publishInfo) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                publishInfo = Request.GetHeaderJsonContent<PublishInfoContent>(HeaderNames.ContentNames.PublishContent);

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(publishInfo.FileName);

                if(file == null) {
                    return BadRequest(new { Reason = "Invalid file name provided" });
                }

                _Logger.LogInformation("User '{username}' publishing file '{fileName}' from '{ipAddress}'", authSession.User.Username, file.FileName, authSession.SourceAddress);

                BunnyAccessDescriptor? oldAccessDescriptor = config.GetAccessDescriptorByFileName(publishInfo.FileName);

                if(!BunnyAccessDescriptorFactory.TryCreate(publishInfo, out BunnyAccessDescriptor accessDescriptor, oldAccessDescriptor?.AccessId, oldAccessDescriptor?.PasswordHash)) {
                    if(accessDescriptor.IsPasswordProtected != publishInfo.IsPasswordProtected) {
                        return BadRequest(new { Reason = "Password hash is not a SHA-256 hash!" });
                    } else {
                        return StatusCode(StatusCodes.Status500InternalServerError);
                    }
                }

                if(oldAccessDescriptor != null) {
                    accessDescriptor.AccessStartTime = oldAccessDescriptor.AccessStartTime;
                    accessDescriptor.AccessId = accessDescriptor.AccessId;
                    config.ReplaceAccessDescriptor(oldAccessDescriptor.FileName, accessDescriptor);
                } else {
                    config.AddAccessDescriptor(accessDescriptor);
                }

                config.Save();

                return Ok(MediaDescriptorFactory.Create(file, accessDescriptor));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to publish file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}