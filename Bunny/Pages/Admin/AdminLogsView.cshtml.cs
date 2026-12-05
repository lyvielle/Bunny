using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminLogsViewModel(SecureSessionController sessionController) : AdminPageModel(sessionController) {
        public List<FileInfo> ServerLogFiles { get; set; } = [];

        public IActionResult OnGet() {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            if(Directory.Exists(AppConfig.LogBasePath)) {
                ServerLogFiles = [.. new DirectoryInfo(AppConfig.LogBasePath).GetFiles("bunnysrv_*.log").OrderByDescending(x => x.Name)];
            }

            return Page();
        }
    }
}
