using Bunny.Shared.Models;
using System.IO;

namespace Bunny.Models {

    public class DownloadContext(MediaDescriptor downloadFile, FileInfo localFile) : BunnyContext(BunnyOperationType.Download) {
        public MediaDescriptor DownloadFile { get; set; } = downloadFile;
        public FileInfo LocalFile { get; set; } = localFile;
    }

    public class UploadContext(MediaDescriptor uploadFile, FileInfo localFile) : BunnyContext(BunnyOperationType.Upload) {
        public MediaDescriptor UploadFile { get; set; } = uploadFile;
        public FileInfo LocalFile { get; set; } = localFile;
    }

    public class BunnyContext(BunnyOperationType operationType) {
        public BunnyOperationType OperationType { get; set; } = operationType;
    }
}