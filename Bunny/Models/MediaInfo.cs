using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class MediaInfo {
        [JsonInclude, JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        [JsonInclude, JsonPropertyName("fileSize")]
        public long FileSize { get; set; } = -1;
        [JsonInclude, JsonPropertyName("uploadTime")]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
        [JsonInclude, JsonPropertyName("isPublished")]
        public bool IsPublished { get; set; } = false;
        [JsonInclude, JsonPropertyName("publicAccessId")]
        public string? PublicAccessId { get; set; } = null;
        [JsonInclude, JsonPropertyName("publicAccessStartTime")]
        public DateTime? PublicAccessStartTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("publicAccessEndTime")]
        public DateTime? PublicAccessEndTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("serveMediaMimeType")]
        public bool ServeMediaMimeType { get; set; } = false;

        public static MediaInfo Create(BunnyFile file, BunnyAccessDescriptor? accessDescriptor = null) {
            return new MediaInfo() {
                Name = file.FileName,
                FileSize = file.FileSize,
                UploadTime = file.UploadTime,
                IsPublished = accessDescriptor != null,
                PublicAccessStartTime = accessDescriptor?.AccessStartTime,
                PublicAccessEndTime = accessDescriptor?.AccessEndTime,
                PublicAccessId = accessDescriptor?.AccessId,
                ServeMediaMimeType = accessDescriptor != null && accessDescriptor.ServeMediaMimeType
            };
        }
    }
}