using BunnySrv.Extensions;
using BunnySrv.Models;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Diagnostics;

namespace BunnySrv.Pages
{
    public class ProtectedDownloadModel(SecureSessionController sessionController) : PageModel {
        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Id { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;

        public string Protocol { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public bool IsDownloadStarted { get; set; } = false;

        protected SecureSessionController SessionController { get; } = sessionController;

        public IActionResult OnGet(string id, bool? downloadStarted) {
            Domain = Request.GetDomain();
            Protocol = Request.GetProtocol();
            Id = id;

#if DEBUG
            if(Domain.StartsWith("localhost")) {
                Protocol = "http";
            }
#endif
            try {
                BunnyConfig config = BunnyConfig.Load();
                BunnyAccessDescriptor? accessDescriptor = config.GetAccessDescriptorByAccessId(id);

                if(accessDescriptor == null) {
                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "File not found" });
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    return BadRequest(new { Reason = "Public file link has expired" });
                }

                if(!accessDescriptor.IsPasswordProtected) {
                    return Redirect("/file?id=" + Id);
                }

                ByteSize fileSize = ByteSize.FromBytes(accessDescriptor.File.FileSize);

                FileName = accessDescriptor.ServeFileName ? accessDescriptor.FileName : accessDescriptor.AccessId;
                FileSize = $"{Math.Round(fileSize.LargestWholeNumberDecimalValue, 2)} {fileSize.LargestWholeNumberDecimalSymbol}";

                if(downloadStarted.HasValue) {
                    IsDownloadStarted = downloadStarted.Value;
                }

                return Page();
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}