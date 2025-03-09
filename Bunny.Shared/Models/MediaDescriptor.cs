using System.Reflection;
using System.Text.Json.Serialization;

namespace Bunny.Shared.Models {
    /// <summary>
    /// Contains JSON data intended to be distributed publicly to describe a file
    /// </summary>
    public class MediaDescriptor {
        // MediaInfo properties
        [JsonInclude, JsonPropertyName("fileName")]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude, JsonPropertyName("fileSize")]
        public long FileSize { get; set; } = -1;
        [JsonInclude, JsonPropertyName("uploadTime")]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
        [JsonInclude, JsonPropertyName("isPublished")]
        public bool IsPublished { get; set; } = false;
        [JsonInclude, JsonPropertyName("publicAccessId")]
        public string? PublicAccessId { get; set; } = null;
        [JsonInclude, JsonPropertyName("uploaderName")]
        public string UploaderName { get; set; } = "Unknown";

        // PublishInfo properties
        [JsonInclude, JsonPropertyName("publicAccessStartTime")]
        public DateTime? PublicAccessStartTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("publicAccessEndTime")]
        public DateTime? PublicAccessEndTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("publicIsPasswordProtected")]
        public bool IsPasswordProtected { get; set; } = false;
        [JsonInclude, JsonPropertyName("serveMimeType")]
        public bool ServeMimeType { get; set; } = false;
        [JsonInclude, JsonPropertyName("serveFileName")]
        public bool ServeFileName { get; set; } = false;

        /// <summary>
        /// Copies the properties of this descriptor to another descriptor, returns the updated descriptor (parameter instance)
        /// </summary>
        /// <param name="descriptor"></param>
        public MediaDescriptor CopyTo(MediaDescriptor descriptor) {
            foreach(PropertyInfo propertyInfo in typeof(MediaDescriptor).GetProperties(BindingFlags.Instance | BindingFlags.Public)) {
                if(propertyInfo.GetCustomAttribute<JsonIncludeAttribute>() == null) {
                    continue;
                }

                object? propertyValue = propertyInfo.GetValue(this);
                propertyInfo.SetValue(descriptor, propertyValue);
            }

            return descriptor;
        }

        /// <summary>
        /// This does not unpublish the media! It only sets It's properties to an unpublished state.
        /// </summary>
        public void SetStateToUnpublished() {
            IsPublished = false;
            PublicAccessId = null;
            PublicAccessStartTime = null;
            PublicAccessEndTime = null;
            IsPasswordProtected = false;
            ServeMimeType = false;
            ServeFileName = false;
        }
    }
}