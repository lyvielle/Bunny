using BunnySrv.Extensions;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin
{
    public class AdminLoginModel : PageModel {

        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;

        public void OnGet() {
            Domain = Request.GetDomain();
            Protocol = Request.GetProtocol();
#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif
        }
    }
}