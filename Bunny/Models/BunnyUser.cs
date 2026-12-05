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

        private const string Pbkdf2Prefix = "pbkdf2$";
        private const int Pbkdf2Iterations = 600_000;

        /// <summary>True for hashes from before PBKDF2; they are replaced at the next successful login.</summary>
        [JsonIgnore]
        public bool NeedsRehash {
            get {
                return !PasswordHash.StartsWith(Pbkdf2Prefix, StringComparison.Ordinal);
            }
        }

        public bool TrySetPlainPassword(string plainPassword) {
            try {
                byte[] salt = RandomNumberGenerator.GetBytes(16);
                byte[] hash = DerivePbkdf2(plainPassword, salt, Pbkdf2Iterations);

                PasswordHash = $"{Pbkdf2Prefix}{Pbkdf2Iterations}${hash.ByteArrayToString()}";
                PasswordSalt = salt.ByteArrayToString();

                return true;
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return false;
            }
        }

        public bool ComparePlainPassword(string plainPassword) {
            if(string.IsNullOrWhiteSpace(PasswordHash) || string.IsNullOrWhiteSpace(PasswordSalt) || string.IsNullOrWhiteSpace(plainPassword)) {
                return false;
            }

            try {
                if(!NeedsRehash) {
                    string[] parts = PasswordHash.Split('$');
                    byte[] expected = parts[2].HexStringToByteArray();
                    byte[] actual = DerivePbkdf2(plainPassword, PasswordSalt.HexStringToByteArray(), int.Parse(parts[1]));

                    return CryptographicOperations.FixedTimeEquals(expected, actual);
                }

                string? passwordSalt = PasswordSalt;
                return TryTransformLegacyPassword(plainPassword, ref passwordSalt, out string legacyHash)
                    && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(PasswordHash), Encoding.ASCII.GetBytes(legacyHash));
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return false;
            }
        }

        /// <summary>
        /// PBKDF2 over the peppered SHA-256 of the password, so a leaked users.cfg is useless without keys.cfg.
        /// </summary>
        private static byte[] DerivePbkdf2(string plainPassword, byte[] salt, int iterations) {
            return Rfc2898DeriveBytes.Pbkdf2(PepperPassword(plainPassword), salt, iterations, HashAlgorithmName.SHA256, 32);
        }

        private static byte[] PepperPassword(string plainPassword) {
            byte[] passwordHashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
            for(int i = 0; i < passwordHashBytes.Length; i++) {
                passwordHashBytes[i] ^= AppConfig.PublicPasswordOffset[i];
            }

            return passwordHashBytes;
        }

        /// <summary>The scheme used before PBKDF2, kept only to verify existing hashes.</summary>
        private static bool TryTransformLegacyPassword(string plainPassword, ref string? passwordSalt, out string passwordHash) {
            passwordHash = string.Empty;
            try {
                if(passwordSalt == null || passwordSalt.Length != 32) {
                    return false;
                }

                byte[] passwordSaltBytes = passwordSalt.HexStringToByteArray();
                using Aes aes = AesFactory.Create(AppConfig.PublicPasswordUserKey, passwordSaltBytes);

                passwordHash = aes.EncryptCbc(PepperPassword(plainPassword)).ByteArrayToString();
                return true;
            } catch(Exception ex) {
                Debug.WriteLine(ex);
            }

            return false;
        }
    }
}