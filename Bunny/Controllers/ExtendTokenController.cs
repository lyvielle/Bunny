using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/license/extend")]
    public class ExtendTokenController(ILogger<ExtendTokenController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<ExtendTokenController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpPost]
        public IActionResult OnPost() {
            string sourceAddress = Request.GetIpAddress() ?? "N/A";
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession userSession)) {
                    return BadRequest(new { Reason = "Unable to validate session" });
                }

                SecureSession session = _SessionController.GetSession<DesktopUserSession>(x => x.GetValue().Uid == userSession.Uid)!;
                if(!_SessionController.ExtendSession(session.SessionId, TimeSpan.FromMinutes(45))) {
                    return BadRequest(new { Reason = "Unable to extend session by 45 minutes" });
                }

                _Logger.LogInformation("Extended user '{username}' session '{sessionId}' by 45 minutes", userSession.User.Username, session.SessionId);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to login user, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

    }
}