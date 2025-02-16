using BunnySrv.Models;
using ByteSizeLib;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Diagnostics;

namespace BunnySrv.Pages {
    public class ProtectedDownloadModel(SecureSessionController sessionController) : PageModel {
        public string Domain { get; protected set; } = Constants.CurrentDomain;
        public string Id { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;

        public string Protocol { get; set; } = "https";

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public bool IsDownloadStarted { get; set; } = false;

        protected SecureSessionController SessionController { get; } = sessionController;

        public void OnGet(string id, bool? downloadStarted) {
            Domain = Request.GetDomain();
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
                    BadRequest(new { Reason = "File not found" });
                    return;
                }

                if(accessDescriptor.File == null) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    BadRequest(new { Reason = "File not found" });
                    return;
                }

                if(accessDescriptor.IsExpired) {
                    config.DeleteAccessDescriptor(accessDescriptor);
                    config.Save();

                    BadRequest(new { Reason = "Public file link has expired" });
                    return;
                }

                if(!accessDescriptor.IsPasswordProtected) {
                    Response.Redirect("/file?id=" + Id);
                    return;
                }

                ByteSize fileSize = ByteSize.FromBytes(accessDescriptor.File.FileSize);

                FileName = accessDescriptor.ServeFileName ? accessDescriptor.FileName : accessDescriptor.AccessId;
                FileSize = $"{Math.Round(fileSize.LargestWholeNumberDecimalValue, 2)} {fileSize.LargestWholeNumberDecimalSymbol}";

                if(downloadStarted.HasValue) {
                    IsDownloadStarted = downloadStarted.Value;
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}