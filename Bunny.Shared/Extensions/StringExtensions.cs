using System.Security.Cryptography;
using System.Text;

namespace Bunny.Shared.Extensions {
    public static class StringExtensions {
        public static string ToSHA256Hash(this string input) {
            return SHA256.HashData(Encoding.UTF8.GetBytes(input)).ByteArrayToString();
        }
    }
}