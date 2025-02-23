using System.Text.Json.Serialization;

namespace Bunny.Shared.Responses {
    public class StatusResponse {
        [JsonPropertyName("success")]
        public bool Success { get; set; } = true;
    }
}