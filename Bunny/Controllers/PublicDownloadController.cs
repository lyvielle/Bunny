using BunnySrv.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("file")]
    public class PublicDownloadController(ILogger<PublicDownloadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<PublicDownloadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet("preview/id/{id}")]
        public IActionResult GetPreviewById(string id) {
            return GetPreview(id, isAccessId: true);
        }

        [HttpGet("preview/{fileName}")]
        public IActionResult GetPreview(string fileName) {
            return GetPreview(fileName, isAccessId: false);
        }

        private IActionResult GetPreview(string searchText, bool isAccessId) {
            try {
                if(!TryGetAccessDescriptor(searchText, isAccessId, out BunnyAccessDescriptor? accessDescriptor, out BunnyFile? file, out ActionResult? errorResult)) {
                    return errorResult;
                }

                // The real name must not unlock a link whose name is hidden; only the random id does
                if(!isAccessId && !accessDescriptor.ServeFileName) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsPasswordProtected) {
                    return BadRequest(new { Reason = "Requested file is password protected" });
                }

                string mimeType = MimeMapper.GetMimeType(Path.GetExtension(file.FileName) ?? string.Empty);
                if(!accessDescriptor.ServeMediaMimeType || (!mimeType.StartsWith("image") && !mimeType.StartsWith("video"))) {
                    return BadRequest(new { Reason = "Requested file does not support previewing" });
                }

                return MediaResponse.Serve(Response, file, mimeType, downloadName: null, headerFileName: null, _Logger);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to serve preview of file '{searchText}'", searchText);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("download")]
        public IActionResult GetDownload([FromQuery(Name = "id")] string accessId) {
            try {
                if(!TryGetAccessDescriptor(accessId, isAccessId: true, out BunnyAccessDescriptor? accessDescriptor, out BunnyFile? file, out ActionResult? errorResult)) {
                    return errorResult;
                }

                if(accessDescriptor.IsPasswordProtected) {
                    return BadRequest(new { Reason = "Requested file is password protected" });
                }

                _Logger.Log(LogLevel.Information, "'{ipAddress}' is downloading {fileName} from public link", Request.GetIpAddress() ?? "N/A", accessDescriptor.FileName);

                string downloadName = GetPublicFileName(accessDescriptor);
                return MediaResponse.Serve(Response, file, "application/octet-stream", downloadName, downloadName, _Logger);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet("protected/download")]
        public IActionResult GetProtectedDownload([FromQuery(Name = "id")] string accessId) {
            try {
                string? sourceAddress = Request.GetIpAddress();
                if(string.IsNullOrWhiteSpace(sourceAddress)) {
                    return StatusCode(StatusCodes.Status500InternalServerError, new { Reason = "Unable to detect source address" });
                }

                string? sessionid = Request.Cookies[AppConfig.CookieSecureDownloadSessionId];
                if(string.IsNullOrWhiteSpace(sessionid)) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Invalid session id" });
                }

                SecureSession<ProtectedDownloadSessionContext>? session = _SessionController.GetSession<ProtectedDownloadSessionContext>(sessionid);
                if(session == null) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Invalid session id" });
                }

                if(!TryGetAccessDescriptor(accessId, isAccessId: true, out BunnyAccessDescriptor? accessDescriptor, out BunnyFile? file, out ActionResult? errorResult)) {
                    return errorResult;
                }

                if(session.GetValue().MediaAccessId != accessId) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Session id does not allow for download of " + accessId });
                }

                if(session.GetValue().SourceAddress != sourceAddress) {
                    return StatusCode(StatusCodes.Status403Forbidden, new { Reason = "Session source address does not match up with current address" });
                }

                _Logger.Log(LogLevel.Information, "'{ipAddress}' is downloading password protected file '{fileName}' from public link", sourceAddress, accessDescriptor.FileName);

                Response.Cookies.Delete(AppConfig.CookieSecureDownloadSessionId);

                string downloadName = GetPublicFileName(accessDescriptor);
                return MediaResponse.Serve(Response, file, "application/octet-stream", downloadName, downloadName, _Logger);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download protected file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>The name a public download is saved as: the real name only if the publisher allowed it.</summary>
        private static string GetPublicFileName(BunnyAccessDescriptor accessDescriptor) {
            return accessDescriptor.ServeFileName
                ? accessDescriptor.FileName
                : accessDescriptor.AccessId + Path.GetExtension(accessDescriptor.FileName);
        }

        [NonAction]
        private bool TryGetAccessDescriptor(string searchText, bool isAccessId,
            [NotNullWhen(true)] out BunnyAccessDescriptor? accessDescriptor, [NotNullWhen(true)] out BunnyFile? file, [NotNullWhen(false)] out ActionResult? errorResult) {
            errorResult = null;
            file = null;

            BunnyConfig config = BunnyConfig.Load();
            accessDescriptor = isAccessId
                ? config.GetAccessDescriptorByAccessId(searchText)
                : config.GetAccessDescriptorByFileName(searchText);

            if(accessDescriptor == null) {
                errorResult = BadRequest(new { Reason = "File not found" });
                return false;
            }

            file = accessDescriptor.File;
            if(file == null || !System.IO.File.Exists(file.StoragePath)) {
                config.DeleteAccessDescriptor(accessDescriptor);
                config.Save();

                errorResult = BadRequest(new { Reason = "File not found" });
                return false;
            }

            if(accessDescriptor.IsExpired) {
                config.DeleteAccessDescriptor(accessDescriptor);
                config.Save();

                errorResult = BadRequest(new { Reason = "Public file link has expired" });
                return false;
            }

            return true;
        }
    }
}
