using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin
{
    [ApiController]
    [Route("/api/admin/login")]
    public class AdminLoginController(ILogger<AdminLoginController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<AdminLoginController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        public record class LoginPayload(string Email, string Password);

        [HttpPost]
        public IActionResult OnPost([FromForm] LoginPayload requestPayload) {
            string sourceAddress = Request.GetIpAddress() ?? "N/A";
            try {
                if(sourceAddress == "N/A") {
                    return BadRequest(new { Reason = "Unable to detect source address" });
                }

                string? userAgent = Request.Headers.UserAgent.FirstOrDefault();
                if(string.IsNullOrWhiteSpace(userAgent)) {
                    return BadRequest(new { Reason = "Missing User-Agent header" });
                }

                _Logger.LogInformation("Attempting administrator login with '{email}' from {ipAddress}", requestPayload.Email, sourceAddress);

                BunnyUserConfig userConfig = BunnyUserConfig.Load();
                BunnyUser? user = userConfig.GetUserByEmail(requestPayload.Email);
                if(user == null) {
                    return BadRequest(new { Reason = "User not found" });
                }

                if(!user.ComparePlainPassword(requestPayload.Password.ToSHA256Hash())) {
                    return BadRequest(new { Reason = "Invalid password" });
                }

                if(user.PrivilegeLevel != PrivilegeLevel.Admin) {
                    return BadRequest(new { Reason = "Missing privilege level" });
                }

                if(user.NeedsRehash && user.TrySetPlainPassword(requestPayload.Password.ToSHA256Hash())) {
                    userConfig.Save();
                }

                _SessionController.DestroySessions<WebUserSession>(x => x.Uid == user.UserID);

                WebUserSession webSession = new(user.Hwid, user.UserID, sourceAddress, userAgent);
                SecureSession<WebUserSession> session = _SessionController.CreateSession(value: webSession, singleResolve: false, TimeSpan.FromMinutes(30));
                
                Response.Cookies.Append(AppConfig.CookieWebUserSessionId, session.SessionId, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict });

                _Logger.LogInformation("Administrator '{username}' (email: '{email}') logged in from {ipAddress}", user.Username, user.Email, sourceAddress);

                return Ok(ResponseObjectFactory.CreateSessionCreateResponse(session.SessionId));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to login user, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}