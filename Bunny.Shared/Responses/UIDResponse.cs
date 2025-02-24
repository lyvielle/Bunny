using System.Text.Json.Serialization;

namespace Bunny.Shared.Responses {
    public class UIDLoginResponse : SessionCreateResponse {
        [JsonPropertyName("uid")]
        public string UID { get; set; } = string.Empty;
    }
}