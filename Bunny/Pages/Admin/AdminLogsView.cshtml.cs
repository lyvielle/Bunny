using BunnySrv.Extensions;
using BunnySrv.Models;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin
{
    public class AdminLogsViewModel(SecureSessionController sessionController) : PageModel {
        private readonly SecureSessionController _SessionController = sessionController;

        public record class ServerLogFile(string FileName, string FileSize, string LastModified);

        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;

        public BunnyUser WebUser { get; set; } = null!;
        public List<ServerLogFile> ServerLogFiles { get; set; } = [];

        public IActionResult OnGet() {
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

            string[] logFiles = Directory.GetFiles("./", "bunnysrv_*.log", SearchOption.AllDirectories);
            foreach(string logFile in logFiles) {
                try {
                    FileInfo fInfo = new(logFile);

                    ByteSize fileSize = ByteSize.FromBytes(fInfo.Length);
                    ServerLogFile serverLogFile = new(
                        FileName: fInfo.Name,
                        FileSize: $"{fileSize.LargestWholeNumberDecimalValue} {fileSize.LargestWholeNumberDecimalSymbol}",
                        LastModified: fInfo.LastAccessTime.ToString("g"));

                    ServerLogFiles.Add(serverLogFile);

                } catch(Exception) { }
            }

            ServerLogFiles = [.. ServerLogFiles.OrderBy(x => x.FileName).Reverse()];

            return Page();
        }
    }
}