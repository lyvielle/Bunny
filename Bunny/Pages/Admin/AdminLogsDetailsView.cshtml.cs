using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminLogsDetailsViewModel(SecureSessionController sessionController) : AdminPageModel(sessionController) {
        public IReadOnlyList<SimplifiedLogEntry> LogEntries { get; set; } = [];
        public FileInfo LogFile { get; set; } = null!;

        public IActionResult OnGet([FromQuery] string file) {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            // Only a bare file name inside the log folder, never a path
            LogFile = new FileInfo(Path.Combine(AppConfig.LogBasePath, Path.GetFileName(file ?? string.Empty)));
            if(!LogFile.Exists || !LogFile.Name.StartsWith("bunnysrv_")) {
                return BadRequest(new { Reason = "Log file not found" });
            }

            try {
                // The logger keeps the file open for writing
                using FileStream stream = new(LogFile.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using StreamReader reader = new(stream);

                LogEntries = LogParser.ParseLogs(reader.ReadToEnd().Split('\n'));
            } catch(Exception) {
                return BadRequest(new { Reason = "Unable to open log file" });
            }

            return Page();
        }
    }
}
