using Bunny.Shared;
using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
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

                // Sliding window: the client extends every 45 minutes, so the session stays alive as long as the client runs
                string sessionId = Request.Headers[HeaderNames.AuthToken].ToString();
                if(!_SessionController.ExtendSession(sessionId, TimeSpan.FromMinutes(60))) {
                    return BadRequest(new { Reason = "Unable to extend session" });
                }

                _Logger.LogInformation("Extended user '{username}' session to 60 minutes from now", userSession.User.Username);

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to extend session, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

    }
}