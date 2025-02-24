using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin {
    public class AdminLoginModel : PageModel {

        public string Domain { get; protected set; } = Constants.CurrentDomain;
        public string Protocol { get; set; } = "https";

        public void OnGet() {
            Domain = Request.GetDomain();
#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif
        }
    }
}