using Bunny.Shared.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace BunnySrv.Pages.ViewControllers {
    [ApiController]
    [Route("file/protected/createsession")]
    public class ProtectedDownloadController(ILogger<ProtectedDownloadController> logger, SecureSessionController sessionController) : ControllerBase {
        protected readonly ILogger<ProtectedDownloadController> _Logger = logger;
        protected readonly SecureSessionController _SessionController = sessionController;

        public record class CreateSessionPayload(string Password);

        [HttpPost]
        public IActionResult OnPost([FromForm] CreateSessionPayload payload, [FromQuery] string id) {
            try {
                string? sourceAddress = Request.GetIpAddress();
                if(string.IsNullOrWhiteSpace(sourceAddress)) {
                    return StatusCode(StatusCodes.Status500InternalServerError, new { Reason = "Unable to detect source address" });
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByAccessId(id);

                if(accessDescriptor == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "Public file link has expired" });
                }

                if(!accessDescriptor.IsPasswordProtected) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "File is not password protected" });
                }

                string inputHash = payload.Password.ToSHA256Hash();
                if(!accessDescriptor.CompareHash(inputHash)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Invalid password" });
                }

                ProtectedDownloadSessionContext sessionContext = new() {
                    MediaAccessId = id, 
                    SourceAddress = sourceAddress
                };

                SecureSession<ProtectedDownloadSessionContext> session = _SessionController.CreateSession(value: sessionContext, singleResolve: true);
                Response.Cookies.Append(Constants.CookieSecureDownloadSessionId, session.SessionId);

                Response.Redirect("file/protected/download?id=" + id);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to set session");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}