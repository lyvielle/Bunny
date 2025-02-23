using System.Text.Json.Serialization;

namespace Bunny.Shared.Requests {
    public class RegisterRequestContent {
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
        [JsonPropertyName("hwid")]
        public string Hwid { get; set; } = string.Empty;
        [JsonPropertyName("license")]
        public string LicenseId { get; set; } = string.Empty;
    }
}