using System.Text.Json.Serialization;

namespace Bunny.Models {
    public class FailReason {
        [JsonInclude]
        public string Reason { get; set; } = string.Empty;
    }
}