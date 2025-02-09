using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    public class ServeAvatarController(ILogger<ServeAvatarController> logger) : ControllerBase {
        protected readonly ILogger<ServeAvatarController> _Logger = logger;

        [HttpGet]
        [Route("/api/avatar/{username}")]
        public IActionResult Get(string username) {
            try {
                if(string.IsNullOrWhiteSpace(username) || username.Contains("..") || username.Contains(Path.DirectorySeparatorChar)) {
                    return BadRequest(new { Reason = "Invalid username" });
                }

                MediaFileResolver.EnsurePathExists(Constants.AvatarBasePath);

                string fullBasePath = Path.GetFullPath(Constants.AvatarBasePath);
                string requestedPath = Path.Combine(fullBasePath, username);
                string fullPath = Path.GetFullPath(requestedPath);

                FileInfo fInfo = new(fullPath);
                if(!fInfo.Exists) {
                    string? filePath = Directory.GetFiles(fullBasePath)
                        .FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).Equals(username, StringComparison.InvariantCultureIgnoreCase));

                    if(string.IsNullOrWhiteSpace(filePath)) {
                        return NotFound();
                    }

                    fInfo = new(filePath);
                }

                if(!fInfo.FullName.StartsWith(fullBasePath, StringComparison.OrdinalIgnoreCase)) {
                    return BadRequest(new { Reason = "Invalid file request" });
                }

                return PhysicalFile(fInfo.FullName, MimeMapper.GetMimeType(fInfo.Extension));
            } catch(Exception ex) {
                _Logger.LogError(ex, "Unable to serve avatar");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}