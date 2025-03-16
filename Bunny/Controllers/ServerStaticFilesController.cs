using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Controllers {
    [ApiController]
    public class ServerStaticFilesController(ILogger<ServerStaticFilesController> logger) : ControllerBase {
        protected readonly ILogger<ServerStaticFilesController> _Logger = logger;

        [HttpGet]
        [Route("/static/{fileName}")]
        public IActionResult Get(string fileName) {
            try {
                if(string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains(Path.DirectorySeparatorChar)) {
                    return BadRequest(new { Reason = "Invalid filename" });
                }

                MediaFileResolver.EnsurePathExists(AppConfig.StaticFileBasePath);

                string fullBasePath = Path.GetFullPath(AppConfig.StaticFileBasePath);
                string requestedPath = Path.Combine(fullBasePath, fileName);
                string fullPath = Path.GetFullPath(requestedPath);

                FileInfo fInfo = new(fullPath);
                if(!fInfo.Exists) {
                    string? filePath = Directory.GetFiles(fullBasePath)
                        .FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).Equals(fileName, StringComparison.InvariantCultureIgnoreCase));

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