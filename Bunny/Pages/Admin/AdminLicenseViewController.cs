using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace BunnySrv.Pages.Admin
{
    [ApiController]
    [Route("api/license")]
    public class AdminLicenseViewController(ILogger<AdminLicenseViewController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<AdminLicenseViewController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        public record class UpdateLicensePayload(string LicenseId, string? ExpiryDate);

        [HttpPost]
        [Route("update")]
        public IActionResult OnPostUpdate([FromForm] UpdateLicensePayload requestPayload) {
            try {
                if(!Request.ValidateWebAuthorizationToken(_SessionController, out WebUserSession webUserSession) || webUserSession.User.PrivilegeLevel != PrivilegeLevel.Admin) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();

                BunnyLicense? license = licenseConfig.GetLicense(requestPayload.LicenseId);
                if(license == null) {
                    return BadRequest(new { Reason = "License not found" });
                }

                DateTime? expiryTime = null;
                if(!string.IsNullOrWhiteSpace(requestPayload.ExpiryDate) && DateTime.TryParse(requestPayload.ExpiryDate, CultureInfo.InvariantCulture, out DateTime expiryTimeParsed)) {
                    expiryTime = expiryTimeParsed;
                }

                license.ExpireTime = expiryTime;
                licenseConfig.Save();

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to update license");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        public record class UnassignLicensePayload(string LicenseId);

        [HttpPost]
        [Route("unassign")]
        public IActionResult OnPostUnassign([FromForm] UnassignLicensePayload requestPayload) {
            try {
                if(!Request.ValidateWebAuthorizationToken(_SessionController, out WebUserSession webUserSession) || webUserSession.User.PrivilegeLevel != PrivilegeLevel.Admin) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();

                BunnyLicense? license = licenseConfig.GetLicense(requestPayload.LicenseId);
                if(license == null) {
                    return BadRequest(new { Reason = "License not found" });
                }

                license.UserId = null;
                license.AssignTime = null;
                licenseConfig.Save();

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to unassign license");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpPost]
        [Route("create")]
        public IActionResult OnPostCreate() {
            try {
                if(!Request.ValidateWebAuthorizationToken(_SessionController, out WebUserSession webUserSession) || webUserSession.User.PrivilegeLevel != PrivilegeLevel.Admin) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
                BunnyLicense license = BunnyLicenseFactory.CreateLicense();

                licenseConfig.AddLicense(license);
                licenseConfig.Save();

                return Ok(new { License = license.Id });
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to create license");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        public record class DeleteLicensePayload(string LicenseId);

        [HttpPost]
        [Route("delete")]
        public IActionResult OnPostDelete([FromForm] DeleteLicensePayload requestPayload) {
            try {
                if(!Request.ValidateWebAuthorizationToken(_SessionController, out WebUserSession webUserSession) || webUserSession.User.PrivilegeLevel != PrivilegeLevel.Admin) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();

                if(!licenseConfig.DeleteLicense(requestPayload.LicenseId)) {
                    return BadRequest(new { Reason = "License not found" });
                }

                licenseConfig.Save();

                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to delete license");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

    }
}