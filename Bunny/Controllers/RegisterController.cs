using Bunny.Shared;
using Bunny.Shared.Requests;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.Mail;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/license/[controller]")]
    public partial class RegisterController(ILogger<RegisterController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<RegisterController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public IActionResult Get([FromHeader(Name = HeaderNames.ContentNames.RegisterContent)] RegisterRequestContent requestContent) {
            string sourceAddress = Request.GetIpAddress() ?? "N/A";
            try {
                if(sourceAddress == "N/A") {
                    return BadRequest(new { Reason = "Unable to detect source address" });
                }

                requestContent = Request.GetHeaderJsonContent<RegisterRequestContent>(HeaderNames.ContentNames.RegisterContent);

                if(!BunnyLicense.ValidateLicenseFormat(requestContent.LicenseId)) {
                    return BadRequest(new { Reason = "Invalid license format" });
                }

                if(!BunnyUser.ValidateHwidFormat(requestContent.Hwid)) {
                    return BadRequest(new { Reason = "Invalid HWID format" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
                BunnyUserConfig userConfig = BunnyUserConfig.Load();

                BunnyLicense? license = licenseConfig.GetLicense(requestContent.LicenseId);
                if(license == null) {
                    return BadRequest(new { Reason = "License not found" });
                }

                if(license.IsAssigned) {
                    return BadRequest(new { Reason = "License is already in use" });
                }

                BunnyUser? user = userConfig.GetUserByEmail(requestContent.Email);
                if(user != null) {
                    // An existing account may take over a free license, e.g. after an admin unassigned it for new hardware
                    if(!user.ComparePlainPassword(requestContent.Password)) {
                        return BadRequest(new { Reason = "User already exists" });
                    }

                    if(user.Blocked) {
                        return BadRequest(new { Reason = "User is blocked" });
                    }

                    user.Hwid = requestContent.Hwid;
                    if(user.NeedsRehash) {
                        user.TrySetPlainPassword(requestContent.Password);
                    }

                    userConfig.Save();
                    _Logger.LogInformation("Rebound existing user '{username}' to hwid '{hwid}'", user.Username, user.Hwid);
                } else {
                    if(requestContent.Username.Length < 3 || requestContent.Username.Length > 15) {
                        return BadRequest(new { Reason = "Username must be between 3 and 15 characters long" });
                    }

                    if(requestContent.Password.Length < 5 || requestContent.Password.Length > 120) {
                        return BadRequest(new { Reason = "Password must be between 5 and 120 characters long" });
                    }

                    if(!ValidateEmail(requestContent.Email)) {
                        return BadRequest(new { Reason = "Invalid email format" });
                    }

                    if(!BunnyUserFactory.TryCreateUser(requestContent.Username, requestContent.Email, requestContent.Password, requestContent.Hwid, PrivilegeLevel.User, out user)) {
                        return BadRequest(new { Reason = "Unable to create user" });
                    }

                    userConfig.AddUser(user);
                    userConfig.Save();

                    _Logger.LogInformation("Registered '{username}' with hwid '{hwid}'", user.Username, user.Hwid);
                }

                license.AssignUser(user);
                licenseConfig.Save();

                _Logger.LogInformation("Assigned license '{licenseId}' to user '{username}' (hwid: {hwid})", license.Id, user.Username, user.Hwid);

                _SessionController.DestroySessions<DesktopUserSession>(x => x.Hwid == user.Hwid);

                DesktopUserSession userSession = new(license.Id, user.UserID, user.Hwid, sourceAddress);
                SecureSession session = _SessionController.CreateSession(value: userSession, singleResolve: false, sessionTime: TimeSpan.FromMinutes(60));

                Response.Cookies.Append(AppConfig.CookieUserSessionId, session.SessionId);

                return Ok(ResponseObjectFactory.CreateUIDLoginResponse(user.UserID, session.SessionId));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to register user, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        public static bool ValidateEmail(string email) {
            return MailAddress.TryCreate(email, out MailAddress? address)
                && address.Address == email
                && address.Host.Contains('.')
                && !address.Host.EndsWith('.');
        }
    }
}
