using System.Text.Json.Serialization;

namespace Bunny.Models {
    public class MediaInfo {
        public static readonly MediaInfo Dummy = new();
        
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

        public override int GetHashCode() {
            return Name.GetHashCode();
        }

        public override bool Equals(object? obj) {
            return obj is MediaInfo mediaInfo && mediaInfo.Name == Name;
        }
    }
}