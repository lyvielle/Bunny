using BunnySrv.Extensions;
using BunnySrv.Models;
using BunnySrv.Utility;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Diagnostics;

namespace BunnySrv.Pages
{
    public class PublicDownloadModel : PageModel {
        public string Domain { get; protected set; } = AppConfig.CurrentDomain;
        public string Id { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;

        public string Protocol { get; set; } = string.Empty;

        public bool ServeMediaMimeType { get; set; } = false;
        public bool ServeMediaAsVideo {
            get {
                return MimeType.StartsWith("video");
            }
        }
        public bool ServeMediaAsImage {
            get {
                return MimeType.StartsWith("image");
            }
        }

        public bool ServeFileName { get; set; }

        public string MimeType { get; set; } = "application/octet-stream";
        public bool IsPasswordProtected { get; set; } = false;

        public IActionResult OnGet(string id) {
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

                ByteSize fileSize = ByteSize.FromBytes(accessDescriptor.File.FileSize);

                string mediaMimeType = MimeMapper.GetMimeType(Path.GetExtension(accessDescriptor.FileName) ?? string.Empty);
                if(mediaMimeType.StartsWith("video") || mediaMimeType.StartsWith("image")) {
                    MimeType = mediaMimeType;
                    ServeMediaMimeType = accessDescriptor.ServeMediaMimeType;
                }

                IsPasswordProtected = accessDescriptor.IsPasswordProtected;

                ServeFileName = accessDescriptor.ServeFileName;
                FileName = accessDescriptor.ServeFileName ? accessDescriptor.FileName : accessDescriptor.AccessId;
                FileSize = $"{Math.Round(fileSize.LargestWholeNumberDecimalValue, 2)} {fileSize.LargestWholeNumberDecimalSymbol}";

                if(IsPasswordProtected) {
                    return Redirect("/file/protected/access?id=" + Uri.EscapeDataString(Id));
                }

                return Page();
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}