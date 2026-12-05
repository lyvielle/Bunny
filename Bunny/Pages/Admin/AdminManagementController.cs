using BunnySrv.Controllers;
using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    [ApiController]
    [Route("api/admin")]
    public class AdminManagementController(ILogger<AdminManagementController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<AdminManagementController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        public record class UserPayload(string UserId);
        public record class FilePayload(string FileName);

        [HttpPost("logout")]
        public IActionResult OnPostLogout() {
            string? sessionId = Request.Cookies[AppConfig.CookieWebUserSessionId];
            if(!string.IsNullOrWhiteSpace(sessionId)) {
                _SessionController.DestroySession(sessionId);
            }

            Response.Cookies.Delete(AppConfig.CookieWebUserSessionId);
            return Ok();
        }

        [HttpPost("users/block")]
        public IActionResult OnPostBlock([FromForm] UserPayload payload) => SetBlocked(payload.UserId, blocked: true);

        [HttpPost("users/unblock")]
        public IActionResult OnPostUnblock([FromForm] UserPayload payload) => SetBlocked(payload.UserId, blocked: false);

        private IActionResult SetBlocked(string userId, bool blocked) {
            try {
                if(!Request.IsAdmin(_SessionController, out WebUserSession adminSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                if(userId == adminSession.Uid) {
                    return BadRequest(new { Reason = "You cannot block your own account" });
                }

                BunnyUserConfig userConfig = BunnyUserConfig.Load();
                BunnyUser? user = userConfig.GetUserByUID(userId);
                if(user == null) {
                    return BadRequest(new { Reason = "User not found" });
                }

                user.Blocked = blocked;
                userConfig.Save();

                if(blocked) {
                    DestroyUserSessions(userId);
                }

                _Logger.LogInformation("Administrator '{admin}' {action} user '{username}'", adminSession.User.Username, blocked ? "blocked" : "unblocked", user.Username);
                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to change blocked state of user '{userId}'", userId);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>Deletes the account, frees its licenses and email, and ends its sessions.</summary>
        [HttpPost("users/delete")]
        public IActionResult OnPostDelete([FromForm] UserPayload payload) {
            try {
                if(!Request.IsAdmin(_SessionController, out WebUserSession adminSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                if(payload.UserId == adminSession.Uid) {
                    return BadRequest(new { Reason = "You cannot delete your own account" });
                }

                BunnyUserConfig userConfig = BunnyUserConfig.Load();
                BunnyUser? user = userConfig.GetUserByUID(payload.UserId);
                if(user == null) {
                    return BadRequest(new { Reason = "User not found" });
                }

                BunnyLicenseConfig licenseConfig = BunnyLicenseConfig.Load();
                foreach(BunnyLicense license in licenseConfig.Licenses.Where(x => x.UserId == user.UserID)) {
                    license.UserId = null;
                    license.AssignTime = null;
                }

                licenseConfig.Save();

                userConfig.DeleteUserByUID(user.UserID);
                userConfig.Save();

                DestroyUserSessions(user.UserID);

                _Logger.LogInformation("Administrator '{admin}' deleted user '{username}' ({email})", adminSession.User.Username, user.Username, user.Email);
                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to delete user '{userId}'", payload.UserId);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpPost("files/delete")]
        public IActionResult OnPostDeleteFile([FromForm] FilePayload payload) {
            try {
                if(!Request.IsAdmin(_SessionController, out WebUserSession adminSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(payload.FileName);
                if(file == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                DeleteController.DeleteStoredFile(config, file);

                _Logger.LogInformation("Administrator '{admin}' deleted file '{fileName}'", adminSession.User.Username, file.FileName);
                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to delete file '{fileName}'", payload.FileName);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpPost("files/unpublish")]
        public IActionResult OnPostUnpublishFile([FromForm] FilePayload payload) {
            try {
                if(!Request.IsAdmin(_SessionController, out WebUserSession adminSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Permission denied" });
                }

                BunnyConfig config = BunnyConfig.Load();
                if(!config.DeleteAccessDescriptor(payload.FileName)) {
                    return BadRequest(new { Reason = "File is not published" });
                }

                config.Save();

                _Logger.LogInformation("Administrator '{admin}' unpublished file '{fileName}'", adminSession.User.Username, payload.FileName);
                return Ok();
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to unpublish file '{fileName}'", payload.FileName);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        private void DestroyUserSessions(string userId) {
            _SessionController.DestroySessions<DesktopUserSession>(x => x.Uid == userId);
            _SessionController.DestroySessions<WebUserSession>(x => x.Uid == userId);
        }
    }
}
