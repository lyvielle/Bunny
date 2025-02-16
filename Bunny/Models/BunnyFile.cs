using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyFile {
        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public long FileSize { get; set; } = -1;
        [JsonInclude]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
    }
}