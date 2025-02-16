using BunnySrv.Factories;
using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RenameController(ILogger<RenameController> logger) : ControllerBase {
        public ILogger<RenameController> _Logger = logger;

        [HttpGet]
        public ActionResult Get([FromHeader(Name = "Auth-Token")] string authToken, [FromHeader(Name = "File-Name-Old")] string fileNameOld, [FromHeader(Name = "File-Name-New")] string fileNameNew) {
            try {
                if(authToken != Constants.UserKey) {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                MediaFileResolver mediaResolver = new();

                BunnyConfig config = BunnyConfig.Load();
                BunnyFile? file = config.GetFile(fileNameOld);
                if(file == null) {
                    return BadRequest(new { Reason = "Invalid file name provided" });
                }

                string pathOld = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(fileNameOld));
                string pathNew = Path.Combine(Constants.MediaBasePath, mediaResolver.GetEncryptedFileName(fileNameNew));

                if(!System.IO.File.Exists(pathOld)) {
                    config.DeleteFile(fileNameOld);
                    config.DeleteAccessDescriptor(fileNameOld);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(System.IO.File.Exists(pathNew)) {
                    return BadRequest(new { Reason = $"A file with the name '{fileNameNew}' already exists" });
                }

                System.IO.File.Move(pathOld, pathNew);

                file.FileName = fileNameNew;

                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByFileName(fileNameOld);
                if(accessDescriptor != null) {
                    accessDescriptor.FileName = fileNameNew;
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