using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BunnySrv.Models {
    public partial class BunnyLicense {

        [JsonPropertyName("license")]
        public string Id { get; set; } = string.Empty;
        [JsonPropertyName("user")]
        public string? UserHwid { get; set; } = null;

        [JsonPropertyName("createTime")]
        public DateTime CreateTime { get; set; } = DateTime.MinValue;
        [JsonPropertyName("assignTime")]
        public DateTime? AssignTime { get; set; } = null;
        [JsonPropertyName("expireTime")]
        public DateTime? ExpireTime { get; set; } = null;

        [JsonIgnore]
        public TimeSpan TimeTillExpired {
            get {
                if(!ExpireTime.HasValue) {
                    return Timeout.InfiniteTimeSpan;
                }

                return DateTime.Now - ExpireTime.Value;
            }
        }

        [JsonIgnore]
        public BunnyUser? User {
            get {
                return string.IsNullOrWhiteSpace(UserHwid) 
                    ? null 
                    : BunnyUserConfig.Load().GetUser(UserHwid);
            }
        }

        [JsonIgnore]
        public bool IsAssigned {
            get {
                return User != null;
            }
        }

        [JsonIgnore]
        public bool IsExpired {
            get {
                return !AssignTime.HasValue || (ExpireTime.HasValue && ExpireTime.Value > DateTime.Now);
            }
        }

        [JsonIgnore]
        public bool IsValid {
            get {
                return !string.IsNullOrWhiteSpace(Id) && AlphanumericRegex().IsMatch(Id) && Id.Length == 32
                    && User != null && !string.IsNullOrWhiteSpace(User.Hwid) && AlphanumericRegex().IsMatch(User.Hwid) && User.Hwid.Length == 32 && !User.Blocked
                    && CreateTime != DateTime.MinValue && AssignTime.HasValue && (!ExpireTime.HasValue || ExpireTime.Value > DateTime.Now);
            }
        }

        [GeneratedRegex("^[a-zA-Z0-9]*$")]
        private static partial Regex AlphanumericRegex();

        public static bool ValidateLicenseFormat(string licenseId) {
            return licenseId.Length == 32 && AlphanumericRegex().IsMatch(licenseId);
        }

        public void AssignUser(BunnyUser user) {
            UserHwid = user.Hwid;
        }
    }
}