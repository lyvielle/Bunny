using Bunny.Shared.Extensions;
using Bunny.Shared.Models;
using BunnySrv.Utility;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyAccessDescriptor {
        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public DateTime? AccessStartTime { get; set; } = null;
        [JsonInclude]
        public DateTime? AccessEndTime { get; set; } = null;

        [JsonInclude]
        public string AccessId { get; set; } = string.Empty;

        [JsonInclude]
        public bool ServeMediaMimeType { get; set; } = false;

        [JsonInclude]
        public bool ServeFileName { get; set;} = false;

        [JsonInclude]
        public bool IsPasswordProtected { get; set; } = false;

        [JsonInclude]
        public string PasswordHash { get; set; } = string.Empty;


        public bool TrySetPasswordHash(string hash) {
            if(TryTransformSHA256Hash(hash, out string transformedHash)) {
                PasswordHash = transformedHash;
                IsPasswordProtected = true;

                return true;
            }

            return false;
        }

        public void ResetPassword() {
            PasswordHash = string.Empty;
            IsPasswordProtected = false;
        }

        public bool CompareHash(string comparisonHash) {
            if(TryTransformSHA256Hash(comparisonHash, out string transformedHash)) {
                return string.Equals(PasswordHash, transformedHash);
            }

            return false;
        }

        private static bool TryTransformSHA256Hash(string inputHash, out string transformedHash) {
            transformedHash = string.Empty;
            try {
                if(inputHash.Length != 64) {
                    return false; // Not a SHA-256 Hash
                }

                byte[] pwdHash = inputHash.HexStringToByteArray();
                for(int i = 0; i < pwdHash.Length; i++) {
                    pwdHash[i] ^= Constants.PublicPasswordOffset[i];
                }

                transformedHash = pwdHash.ByteArrayToString();
                return true;
            } catch(Exception) {
                return false; // Not a SHA-256 hash
            }
        }

        [JsonIgnore]
        public BunnyFile? File {
            get {
                return BunnyConfig.Load().GetFile(FileName);
            }
        }

        [JsonIgnore]
        public bool IsExpired {
            get {
                return File == null || (AccessEndTime.HasValue && DateTime.Now > AccessEndTime.Value);
            }
        }
    }
}