using System.Text.Json.Serialization;

namespace Bunny.Shared.Responses {
    public class FailResponse : StatusResponse {
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;
    }
}