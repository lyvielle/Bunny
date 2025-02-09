using BunnySrv.Models;
using BunnySrv.Utility;
using ByteSizeLib;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Diagnostics;

namespace BunnySrv.Pages {
    public class PublicDownloadModel : PageModel {
        public string Domain { get; protected set; } = Constants.CurrentDomain;
        public string Id { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;

        public string Protocol { get; set; } = "https";

        public bool ServeMediaMimeType { get; set; } = false;
        public bool ServeMediaAsVideo {
            get {
                return MimeType.StartsWith("video");
            }
        }

        public string MimeType { get; set; } = "application/octet-stream";

        public void OnGet(string id) {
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

                ByteSize fileSize = ByteSize.FromBytes(accessDescriptor.File.FileSize);

                string mediaMimeType = MimeMapper.GetMimeType(Path.GetExtension(accessDescriptor.FileName) ?? string.Empty);
                if(mediaMimeType.StartsWith("video") || mediaMimeType.StartsWith("image")) {
                    MimeType = mediaMimeType;
                    ServeMediaMimeType = accessDescriptor.ServeMediaMimeType;
                }

                FileName = accessDescriptor.FileName;
                FileSize = $"{Math.Round(fileSize.LargestWholeNumberDecimalValue, 2)} {fileSize.LargestWholeNumberDecimalSymbol}";
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}