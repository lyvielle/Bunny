using BunnySrv.Extensions;
using BunnySrv.Models;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin
{
    public class AdminLogsDetailsViewModel(SecureSessionController sessionController) : PageModel {
        private readonly SecureSessionController _SessionController = sessionController;

        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;

        public BunnyUser WebUser { get; set; } = null!;
        public string LogText { get; set; } = string.Empty;

        public string LogFileName { get; set; } = string.Empty;
        public string LogFileSize { get; set; } = string.Empty;

        public IActionResult OnGet([FromQuery] string file) {
            Domain = Request.GetDomain();
            Protocol = Request.GetProtocol();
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

            FileInfo fileInfo = new($"./{file}");
            if(!fileInfo.Exists) {
                string[] logFiles = Directory.GetFiles("./", "bunnysrv_*.log", SearchOption.AllDirectories);
                string? logFilePath = logFiles.FirstOrDefault(x => x.EndsWith(file));
                
                if(string.IsNullOrWhiteSpace(logFilePath)) {
                    return BadRequest(new { Reason = "Log file not found" });
                }

                fileInfo = new(logFilePath);
            }

            try {
                ByteSize logFileSize = ByteSize.FromBytes(fileInfo.Length);

                var logEntries = LogParser.ParseLogs(System.IO.File.ReadAllLines(fileInfo.FullName));

                LogText = string.Join('\n', logEntries.Select(x => x.ToString().Trim()));
                LogFileName = fileInfo.Name;
                LogFileSize = $"{logFileSize.LargestWholeNumberDecimalValue} {logFileSize.LargestWholeNumberDecimalSymbol}";
            } catch(Exception) {
                return BadRequest(new { Reason = "Unable to open log file" });
            }

            return Page();
        }
    }
}
