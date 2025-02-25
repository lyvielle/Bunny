using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyFile {
        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public long FileSize { get; set; } = -1;
        [JsonInclude]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
        [JsonInclude]
        public string UploaderLastKnownName { get; set; } = "Unknown";
        [JsonInclude]
        public string UploaderUID { get; set; } = string.Empty;

        public string GetUploaderName() {
            if(!string.IsNullOrWhiteSpace(UploaderUID)) {
                return BunnyUserConfig.Load().GetUserByUID(UploaderUID)?.Username ?? UploaderLastKnownName;
            }

            return UploaderLastKnownName;
        }
    }
}