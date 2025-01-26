using System.IO;

namespace Bunny.Models {

    public class DownloadContext(MediaInfo downloadFile, FileInfo localFile) : BunnyContext(BunnyOperationType.Download) {
        public MediaInfo DownloadFile { get; set; } = downloadFile;
        public FileInfo LocalFile { get; set; } = localFile;
    }

    public class UploadContext(MediaInfo uploadFile, FileInfo localFile) : BunnyContext(BunnyOperationType.Upload) {
        public MediaInfo UploadFile { get; set; } = uploadFile;
        public FileInfo LocalFile { get; set; } = localFile;
    }

    public class BunnyContext(BunnyOperationType operationType) {
        public BunnyOperationType OperationType { get; set; } = operationType;
    }
}