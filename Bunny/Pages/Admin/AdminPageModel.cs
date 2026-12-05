using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin {
    /// <summary>Base for every signed-in admin page; the admin layout reads its properties.</summary>
    public abstract class AdminPageModel(SecureSessionController sessionController) : PageModel {
        protected SecureSessionController SessionController { get; } = sessionController;

        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;
        public BunnyUser WebUser { get; set; } = null!;

        /// <summary>Returns null when the request comes from a signed-in admin, otherwise a redirect to the login page.</summary>
        protected IActionResult? Authorize() {
            Domain = Request.GetDomain();
            Protocol = Request.GetProtocol();
#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif
            if(!Request.ValidateWebAuthorizationToken(SessionController, out WebUserSession webUserSession)
                || (WebUser = webUserSession.User) == null || WebUser.PrivilegeLevel != PrivilegeLevel.Admin) {
                return Redirect("/admin/login");
            }

            return null;
        }
    }
}
