using BunnySrv.Models;
using BunnySrv.Utility;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminFilesViewModel(SecureSessionController sessionController, ILogger<AdminFilesViewModel> logger) : AdminPageModel(sessionController) {
        public record class FileRow(BunnyFile File, BunnyAccessDescriptor? AccessDescriptor, MediaResponse.Integrity Integrity);

        public List<FileRow> Files { get; set; } = [];

        public IActionResult OnGet() {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            BunnyConfig config = BunnyConfig.Load();
            foreach(BunnyFile file in config.GetFiles().OrderByDescending(x => x.UploadTime)) {
                MediaResponse.Integrity integrity;
                try {
                    integrity = MediaResponse.Check(file);
                } catch(Exception ex) {
                    logger.LogWarning(ex, "Unable to check file '{fileName}'", file.FileName);
                    integrity = MediaResponse.Integrity.Incomplete;
                }

                Files.Add(new FileRow(file, config.GetAccessDescriptorByFileName(file.FileName), integrity));
            }

            return Page();
        }
    }
}
