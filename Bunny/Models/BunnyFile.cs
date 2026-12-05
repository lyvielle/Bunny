using BunnySrv.Utility;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyFile {
        public const int MaxFileNameLength = 255;

        /// <summary>Hardcoded key and IV, no header. Every file uploaded before key versions existed.</summary>
        public const int KeyVersionLegacy = 0;
        /// <summary>Per-server media key, random IV stored in the first 16 bytes of the file.</summary>
        public const int KeyVersionMediaKey = 1;

        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public long FileSize { get; set; } = -1;
        [JsonInclude]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
        [JsonInclude]
        public string UploaderLastKnownName { get; set; } = "Unknown";
        [JsonInclude]
        public string UploaderUID { get; set; } = string.Empty;

        /// <summary>Name of the file in the media folder; null for legacy files, whose name is derived from <see cref="FileName"/>.</summary>
        [JsonInclude]
        public string? StorageName { get; set; } = null;
        [JsonInclude]
        public int KeyVersion { get; set; } = KeyVersionLegacy;

        [JsonIgnore]
        public string StoragePath {
            get {
                return Path.Combine(AppConfig.MediaBasePath, StorageName ?? MediaFileResolver.GetLegacyStorageName(FileName));
            }
        }

        public MediaReadStream OpenRead() {
            return KeyVersion switch {
                KeyVersionLegacy => MediaReadStream.Open(StoragePath, AppConfig.ConfigKey, AppConfig.ConfigIV),
                KeyVersionMediaKey => MediaReadStream.Open(StoragePath, AppConfig.MediaKey, null),
                _ => throw new NotSupportedException($"Unknown key version {KeyVersion}")
            };
        }

        public string GetUploaderName() {
            if(!string.IsNullOrWhiteSpace(UploaderUID)) {
                return BunnyUserConfig.Load().GetUserByUID(UploaderUID)?.Username ?? UploaderLastKnownName;
            }

            return UploaderLastKnownName;
        }

        public static bool ValidateFileName(string fileName, out string reason) {
            reason = string.Empty;
            if(string.IsNullOrWhiteSpace(fileName)) {
                reason = "File name cannot be empty";
            } else if(fileName.Length > MaxFileNameLength) {
                reason = $"File name cannot be longer than {MaxFileNameLength} characters";
            } else if(fileName.IndexOfAny(['/', '\\']) >= 0 || fileName.Any(char.IsControl)) {
                reason = "File name cannot contain slashes or control characters";
            }

            return reason.Length == 0;
        }
    }
}
