using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BunnySrv.Models {
    public partial class BunnyUser {
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
        [JsonPropertyName("hwid")]
        public string Hwid { get; set; } = string.Empty;
        [JsonPropertyName("privilegeLevel")]
        public PrivilegeLevel PrivilegeLevel { get; set; } = PrivilegeLevel.Anonymous;
        [JsonPropertyName("blocked")]
        public bool Blocked { get; set; } = false;
        public DateTime RegisterTime { get; set; } = DateTime.Now;

        [GeneratedRegex("^[a-zA-Z0-9]*$")]
        private static partial Regex AlphanumericRegex();

        public static bool ValidateHwidFormat(string hwid) {
            return hwid.Length == 32 && AlphanumericRegex().IsMatch(hwid);
        }
    }
}