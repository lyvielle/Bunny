using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class PublishInfo {
        [JsonInclude, JsonPropertyName("fileName")]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude, JsonPropertyName("accessEndTime")]
        public DateTime? AccessEndTime { get; set; } = null;
        [JsonInclude, JsonPropertyName("serveMimeType")]
        public bool ServeMimeType { get; set; } = false;
    }
}