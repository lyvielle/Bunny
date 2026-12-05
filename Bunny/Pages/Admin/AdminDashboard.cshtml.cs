using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminDashboardModel(SecureSessionController sessionController) : AdminPageModel(sessionController) {
        public int UserCount { get; set; }
        public int LicenseCount { get; set; }
        public int AssignedLicenseCount { get; set; }
        public int FileCount { get; set; }
        public long TotalFileSize { get; set; }
        public int PublishedCount { get; set; }

        public IActionResult OnGet() {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            BunnyConfig config = BunnyConfig.Load();
            BunnyFile[] files = config.GetFiles();
            List<BunnyLicense> licenses = BunnyLicenseConfig.Load().Licenses;

            UserCount = BunnyUserConfig.Load().Users.Count;
            LicenseCount = licenses.Count;
            AssignedLicenseCount = licenses.Count(x => x.IsAssigned);
            FileCount = files.Length;
            TotalFileSize = files.Sum(x => Math.Max(0, x.FileSize));
            PublishedCount = config.AccessDescriptors.Count;

            return Page();
        }
    }
}
