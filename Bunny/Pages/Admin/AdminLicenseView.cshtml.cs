using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminLicenseViewModel(SecureSessionController sessionController) : AdminPageModel(sessionController) {
        public List<BunnyLicense> Licenses { get; set; } = [];

        public IActionResult OnGet() {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            Licenses = [.. BunnyLicenseConfig.Load().Licenses.OrderByDescending(x => x.CreateTime)];
            return Page();
        }
    }
}
