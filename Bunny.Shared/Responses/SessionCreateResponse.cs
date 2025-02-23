using System.Text.Json.Serialization;

namespace Bunny.Shared.Responses {
    public class SessionCreateResponse : StatusResponse {
        [JsonPropertyName("session")]
        public string SessionId { get; set; } = string.Empty;
    }
}