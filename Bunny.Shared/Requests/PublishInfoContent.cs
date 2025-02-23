using System.Text.Json.Serialization;

namespace Bunny.Shared.Requests {
    /// <summary>
    /// Contains JSON data intended to request publishing a file to the server
    /// </summary>
    public class PublishInfoContent {
        [JsonInclude, JsonPropertyName("fileName")]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude, JsonPropertyName("accessStartTime")]
        public DateTime? AccessEndTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("serveMimeType")]
        public bool ServeMimeType { get; set; } = false;
        [JsonInclude, JsonPropertyName("serveFileName")]
        public bool ServeFileName { get; set; } = false;
        [JsonInclude, JsonPropertyName("passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;
        [JsonInclude, JsonPropertyName("isPasswordProtected")]
        public bool IsPasswordProtected { get; set; } = false;
    }
}