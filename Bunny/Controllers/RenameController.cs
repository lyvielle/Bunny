using Bunny.Shared;
using Bunny.Shared.Requests;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BunnySrv.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class RenameController(ILogger<RenameController> logger, SecureSessionController sessionController) : ControllerBase {
        private readonly ILogger<RenameController> _Logger = logger;
        private readonly SecureSessionController _SessionController = sessionController;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = HeaderNames.ContentNames.RenameContent)] FileRenameRequestContent requestContent) {
            try {
                if(!Request.ValidateDesktopAuthorizationToken(_SessionController, out DesktopUserSession authSession)) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                requestContent = JsonSerializer.Deserialize<FileRenameRequestContent>(Request.Headers[HeaderNames.ContentNames.RenameContent][0]!)!;

                MediaFileResolver mediaResolver = new();

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(requestContent.FileNameOld);
                if(file == null) {
                    return BadRequest(new { Reason = "Invalid file name provided" });
                }

                string pathOld = Path.Combine(AppConfig.MediaBasePath, mediaResolver.GetEncryptedFileName(requestContent.FileNameOld));
                string pathNew = Path.Combine(AppConfig.MediaBasePath, mediaResolver.GetEncryptedFileName(requestContent.FileNameNew));

                _Logger.LogInformation("User '{username}' renames file '{fileNameOld}' to '{fileNameNew}'", authSession.User.Username, requestContent.FileNameOld, requestContent.FileNameNew);

                if(!System.IO.File.Exists(pathOld)) {
                    config.DeleteFile(requestContent.FileNameOld);
                    config.DeleteAccessDescriptor(requestContent.FileNameOld);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(System.IO.File.Exists(pathNew)) {
                    return BadRequest(new { Reason = $"A file with the name '{requestContent.FileNameNew}' already exists" });
                }

                System.IO.File.Move(pathOld, pathNew);

                file.FileName = requestContent.FileNameNew;

                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByFileName(requestContent.FileNameOld);
                if(accessDescriptor != null) {
                    accessDescriptor.FileName = requestContent.FileNameNew;
                }

                config.Save();

                return Ok(MediaDescriptorFactory.Create(file, accessDescriptor));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to rename file");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}