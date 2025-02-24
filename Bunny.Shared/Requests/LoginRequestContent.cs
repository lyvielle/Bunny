using System.Text.Json.Serialization;

namespace Bunny.Shared.Requests {
    public class LoginRequestContent {
        [JsonPropertyName("hwid")]
        public string Hwid { get; set; } = string.Empty;
        [JsonPropertyName("license")]
        public string LicenseId { get; set; } = string.Empty;
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
        [JsonPropertyName("password")]
        public string Password { get; set; } = string.Empty;
    }
}