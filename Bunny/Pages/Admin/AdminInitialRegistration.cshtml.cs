using BunnySrv.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BunnySrv.Pages.Admin
{
    public class AdminInitialRegistrationModel : PageModel {
        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Protocol { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;

        public IActionResult OnGet([FromRoute] string token) {
            if(Program.OnceAdminAccountToken != token || string.IsNullOrWhiteSpace(Program.OnceAdminAccountToken)) {
                return StatusCode(StatusCodes.Status404NotFound);
            }

            Token = token;
            Domain = Request.GetDomain();
            Protocol = Request.GetProtocol();
#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif

            return Page();
        }
    }
}