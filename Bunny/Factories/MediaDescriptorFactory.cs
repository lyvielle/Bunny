using Bunny.Shared.Models;
using BunnySrv.Models;

namespace BunnySrv.Factories {
    public static class MediaDescriptorFactory {
        public static MediaDescriptor Create(BunnyFile file, BunnyAccessDescriptor? accessDescriptor = null) {
            return new MediaDescriptor() {
                FileName = file.FileName,
                FileSize = file.FileSize,
                UploadTime = file.UploadTime,
                UploaderName = file.GetUploaderName(),
                IsPublished = accessDescriptor != null && !accessDescriptor.IsExpired,
                PublicAccessId = accessDescriptor?.AccessId,
                PublicAccessStartTime = accessDescriptor?.AccessStartTime,
                PublicAccessEndTime = accessDescriptor?.AccessEndTime,
                IsPasswordProtected = accessDescriptor?.IsPasswordProtected ?? false,
                ServeMimeType = accessDescriptor?.ServeMediaMimeType ?? false,
                ServeFileName = accessDescriptor?.ServeFileName ?? false
            };
        }
    }
}