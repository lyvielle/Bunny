using Bunny.Shared.Extensions;
using BunnySrv.Extensions;
using BunnySrv.Factories;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BunnySrv.Models {
    public partial class BunnyUser {
        [JsonPropertyName("uid")]
        public string UserID { get; set; } = string.Empty;
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
        [JsonPropertyName("passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;
        [JsonPropertyName("passwordSalt")]
        public string PasswordSalt { get; set; } = string.Empty;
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
            return hwid.Length == 64 && AlphanumericRegex().IsMatch(hwid);
        }

        public bool TrySetPlainPassword(string plainPasword) {
            string? passwordSalt = null;
            if(TryTransformPlainPassword(plainPasword, ref passwordSalt, out string passwordHash)) {
                PasswordHash = passwordHash;
                PasswordSalt = passwordSalt!;

                return true;
            } else {
                return false;
            }
        }

        public bool ComparePlainPassword(string plainPassword) {
            if(string.IsNullOrWhiteSpace(PasswordHash) || string.IsNullOrWhiteSpace(PasswordSalt) || string.IsNullOrWhiteSpace(plainPassword)) {
                return false;
            }

            string? passwordSalt = PasswordSalt;
            if(TryTransformPlainPassword(plainPassword, ref passwordSalt, out string passwordHash)) {
                return PasswordHash.Equals(passwordHash);
            } else {
                return false;
            }
        }

        private static bool TryTransformPlainPassword(string plainPassword, ref string? passwordSalt, out string passwordHash) {
            passwordHash = string.Empty;
            try {
                byte[] passwordHashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
                for(int i = 0; i < passwordHashBytes.Length; i++) {
                    passwordHashBytes[i] ^= AppConfig.PublicPasswordOffset[i];
                }

                byte[] passwordSaltBytes;
                if(passwordSalt != null && passwordSalt.Length == 32) {
                    passwordSaltBytes = passwordSalt.HexStringToByteArray();
                } else {
                    passwordSaltBytes = new byte[16];
                    Random.Shared.NextBytes(passwordSaltBytes);
                }

                using Aes aes = AesFactory.Create(AppConfig.PublicPasswordUserKey, passwordSaltBytes);

                passwordHashBytes = aes.EncryptCbc(passwordHashBytes);

                passwordHash = passwordHashBytes.ByteArrayToString();
                passwordSalt = passwordSaltBytes.ByteArrayToString();

                return true;

            } catch(Exception ex) {
                Debug.WriteLine(ex);
            }

            return false;
        }
    }
}