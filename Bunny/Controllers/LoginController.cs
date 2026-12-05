using Bunny.Shared;
using Bunny.Shared.Requests;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/license/[controller]")]
    public class LoginController(ILogger<LoginController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<LoginController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public IActionResult Get([FromHeader(Name = HeaderNames.ContentNames.LoginContent)] LoginRequestContent loginContent) {
            string sourceAddress = Request.GetIpAddress() ?? "N/A";
            try {
                if(sourceAddress == "N/A") {
                    return BadRequest(new { Reason = "Unable to detect source address" });
                }

                loginContent = Request.GetHeaderJsonContent<LoginRequestContent>(HeaderNames.ContentNames.LoginContent);

                BunnyLicense? license = BunnyLicenseConfig.Load().GetLicense(loginContent.LicenseId);
                if(license == null) {
                    return BadRequest(new { Reason = "License ID is invalid" });
                }

                if(!license.IsAssigned || license.User == null) {
                    return BadRequest(new { Reason = "License is not assigned to an user" });
                }

                if(license.IsExpired) {
                    return BadRequest(new { Reason = "License is expired" });
                }

                if(!license.IsValid) {
                    return BadRequest(new { Reason = "Provided license is temporarily unavailable" });
                }

                if(license.User.Hwid != loginContent.Hwid) {
                    return BadRequest(new { Reason = "Mismatch between assigned user and requesting user" });
                }

                BunnyUserConfig userConfig = BunnyUserConfig.Load();
                BunnyUser? user = userConfig.GetUserByEmail(loginContent.Email);
                if(user == null) {
                    return BadRequest(new { Reason = "User not found" });
                }

                if(license.UserId != user.UserID) {
                    return BadRequest(new { Reason = "License is not assigned to this user" });
                }

                if(user.Hwid != loginContent.Hwid) {
                    return BadRequest(new { Reason = "Mismatch between hardware ID" });
                }

                if(!user.ComparePlainPassword(loginContent.Password)) {
                    return BadRequest(new { Reason = "Wrong password" });
                }

                if(user.NeedsRehash && user.TrySetPlainPassword(loginContent.Password)) {
                    userConfig.Save();
                }

                _SessionController.DestroySessions<DesktopUserSession>(x => x.Hwid == loginContent.Hwid);

                DesktopUserSession userSession = new(license.Id, user.UserID, user.Hwid, sourceAddress);
                SecureSession<DesktopUserSession> session = _SessionController.CreateSession(value: userSession, singleResolve: false, sessionTime: TimeSpan.FromMinutes(60));

                Response.Cookies.Append(AppConfig.CookieUserSessionId, session.SessionId);

                _Logger.LogInformation("User '{username}' logged in from '{ipAddress}'", user.Username, sourceAddress);

                return Ok(ResponseObjectFactory.CreateUIDLoginResponse(user.UserID, session.SessionId));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to login user, requesting from '{ipAddress}'", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}