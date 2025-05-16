using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin
{
    public class AdminLicenseViewModel(SecureSessionController sessionController) : PageModel {
        private readonly SecureSessionController _SessionController = sessionController;

        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;

        public BunnyUser WebUser { get; set; } = null!;
        public List<BunnyLicense> Licenses { get; set; } = [];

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

            Licenses.AddRange(BunnyLicenseConfig.Load().Licenses);

            return Page();
        }
    }
}