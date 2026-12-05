using Bunny.Shared;
using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin
{
    [ApiController]
    [Route("api/admin/once")]
    public class AdminInitialRegistrationController(ILogger<AdminInitialRegistrationController> logger) : ControllerBase {
        private readonly ILogger<AdminInitialRegistrationController> _Logger = logger;
        private static readonly object _Lock = new();

        public record class OnceRegisterPayload(string Username, string Email, string Password, string Hwid);

        [HttpPost]
        public IActionResult OnPost([FromForm] OnceRegisterPayload requestPayload, [FromHeader(Name = HeaderNames.AdminOnceToken)] string onceToken) {
            string sourceAddress = Request.GetIpAddress() ?? "N/A";
            try {
                if(sourceAddress == "N/A") {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Unable to detect source address" });
                }

                lock(_Lock) {
                    if(string.IsNullOrWhiteSpace(Program.OnceAdminAccountToken) || Program.OnceAdminAccountToken != onceToken) {
                        return StatusCode(StatusCodes.Status404NotFound);
                    }

                    if(!BunnyUser.ValidateHwidFormat(requestPayload.Hwid)) {
                        return BadRequest(new { Reason = "Invalid hwid format" });
                    }

                    BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
                    BunnyUserConfig userConfig = BunnyUserConfig.Load();

                    BunnyLicense license = BunnyLicenseFactory.CreateLicense();
                    if(!BunnyUserFactory.TryCreateUser(requestPayload.Username, requestPayload.Email, requestPayload.Password.ToSHA256Hash(), requestPayload.Hwid, PrivilegeLevel.Admin, out BunnyUser adminUser)) {
                        return StatusCode(StatusCodes.Status500InternalServerError, new { Reason = "Unable to create admin account" });
                    }

                    userConfig.AddUser(adminUser);
                    userConfig.Save();

                    license.AssignUser(adminUser);
                    licenseConfig.AddLicense(license);

                    licenseConfig.Save();

                    Program.OnceAdminAccountToken = string.Empty;

                    _Logger.LogInformation("Created administrator account '{username}' (email: {email}), used up once-token, requested from {ipAddress}", adminUser.Username, adminUser.Email, sourceAddress);
                }

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to register administrator account, requesting from {ipAddress}", sourceAddress);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}