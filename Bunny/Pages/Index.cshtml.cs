using BunnySrv.Extensions;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Reflection;

namespace BunnySrv.Pages
{
    public class IndexModel : PageModel {
        public string Version { get; } = Assembly.GetExecutingAssembly().GetName()!.Version!.ToString();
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
