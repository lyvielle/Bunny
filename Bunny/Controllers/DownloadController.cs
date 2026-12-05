using Bunny.Shared;
using BunnySrv.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class DownloadController(ILogger<DownloadController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<DownloadController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public IActionResult Get([FromHeader(Name = HeaderNames.FileName)] string fileName) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                BunnyFile? file = BunnyConfig.Load().FindFile(fileName);
                if(file == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                _Logger.LogInformation("User '{username}' downloading '{fileName}' from '{ipAddress}'", authSession.User.Username, file.FileName, authSession.SourceAddress);

                return MediaResponse.Serve(Response, file, "application/octet-stream", downloadName: file.FileName, headerFileName: file.FileName, _Logger);
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to download file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
