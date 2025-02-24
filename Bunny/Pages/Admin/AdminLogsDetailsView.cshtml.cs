using BunnySrv.Models;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin {
    public class AdminLogsDetailsViewModel(SecureSessionController sessionController) : PageModel {
        private readonly SecureSessionController _SessionController = sessionController;

        public string Domain { get; protected set; } = Constants.CurrentDomain;
        public string Protocol { get; set; } = "https";

        public BunnyUser WebUser { get; set; } = null!;
        public string LogText { get; set; } = string.Empty;

        public string LogFileName { get; set; } = string.Empty;
        public string LogFileSize { get; set; } = string.Empty;

        public IActionResult OnGet([FromQuery] string file) {
            Domain = Request.GetDomain();
#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif

            if(!Request.ValidateWebAuthorizationToken(_SessionController, out WebUserSession webUserSession)) {
                return Redirect("/admin/login");
            }

            if((WebUser = webUserSession.User) == null || webUserSession.User.PrivilegeLevel != PrivilegeLevel.Admin) {
                return Redirect("/admin/login");
            }

            FileInfo fInfo = new($"./{file}");
            if(!fInfo.Exists) {
                string[] logFiles = Directory.GetFiles("./", "bunnysrv_*.log", SearchOption.AllDirectories);
                string? logFilePath = logFiles.FirstOrDefault(x => x.EndsWith(file));
                
                if(string.IsNullOrWhiteSpace(logFilePath)) {
                    return BadRequest(new { Reason = "Log file not found" });
                }

                fInfo = new(logFilePath);
            }

            try {
                ByteSize logFileSize = ByteSize.FromBytes(fInfo.Length);

                LogText = System.IO.File.ReadAllText(fInfo.FullName);
                LogFileName = fInfo.Name;
                LogFileSize = $"{logFileSize.LargestWholeNumberDecimalValue} {logFileSize.LargestWholeNumberDecimalSymbol}";
            } catch(Exception) {
                return BadRequest(new { Reason = "Unable to open log file" });
            }

            return Page();
        }
    }
}
