using System.Text.Json.Serialization;

namespace Bunny.Shared.Requests {
    public class FileRenameRequestContent {
        [JsonPropertyName("fileNameOld")]
        public string FileNameOld { get; set; } = string.Empty;
        [JsonPropertyName("fileNameNew")]
        public string FileNameNew { get; set; } = string.Empty;
    }
}