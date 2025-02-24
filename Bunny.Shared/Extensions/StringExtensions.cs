using System.Security.Cryptography;
using System.Text;

namespace Bunny.Shared.Extensions {
    public static class StringExtensions {
        public static string ToSHA256Hash(this string input) {
            return SHA256.HashData(Encoding.UTF8.GetBytes(input)).ByteArrayToString();
        }

        public static string OffsetSHA256Hash(this string input, byte[] offsetHash) {
            if(offsetHash.Length != 32) {
                throw new InvalidOperationException("Offset hash must be 32 bytes long");
            }

            try {
                byte[] hashBytes = input.HexStringToByteArray();
                for(int i = 0; i < hashBytes.Length; i++) {
                    hashBytes[i] ^= offsetHash[i];
                }

                return hashBytes.ByteArrayToString();
            } catch(Exception ex) {
                throw new InvalidOperationException("Input is not a SHA-256 hash", ex);
            }
        }
    }
}