using Bunny.Shared;
using Bunny.Shared.Requests;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/license/[controller]")]
    public class RegisterController(ILogger<RegisterController> logger, SecureSessionController sessionController) : ControllerBase {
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
                    return BadRequest(new { Reason = "Invalid hwid format" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
                BunnyUserConfig userConfig = BunnyUserConfig.Load();

                BunnyLicense? license = licenseConfig.GetLicense(requestContent.LicenseId);
                if(license == null) {
                    return BadRequest(new { Reason = "License not found" });
                }

                BunnyUser? user = userConfig.GetUser(requestContent.Hwid);
                if(user != null) {
                    return BadRequest(new { Reason = "User already exists" });
                }

                if(license.IsAssigned) {
                    return BadRequest(new { Reason = "License is already in use" });
                }

                if(requestContent.Username.Length < 3) {
                    return BadRequest(new { Reason = "Username too short" });
                }

                if(requestContent.Username.Length < 15) {
                    return BadRequest(new { Reason = "Username too long" });
                }

                user = BunnyUserFactory.CreateUser(requestContent.Username, requestContent.Hwid, PrivilegeLevel.User);
                
                userConfig.AddUser(user);
                userConfig.Save();

                _Logger.LogInformation("Registered '{username}' with hwid '{hwid}'", user.Username, user.Hwid);

                license.AssignUser(user);
                licenseConfig.Save();

                _Logger.LogInformation("Assigned license '{licenseId}' to user '{username}' (hwid: {hwid})", license.Id, user.Username, user.Hwid);

                UserSession userSession = new(license.Id, user.Hwid, sourceAddress);
                SecureSession session = _SessionController.CreateSession(value: userSession, singleResolve: false, sessionTime: TimeSpan.FromMinutes(60));

                return Ok(ResponseObjectFactory.CreateSessionCreateResponse(session.SessionId));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to register user, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
