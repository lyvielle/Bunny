using Bunny.Shared.Extensions;
using BunnySrv.Factories;
using System.Security.Cryptography;
using System.Text;

namespace BunnySrv.Utility {
    public static class MediaFileResolver {
        /// <summary>
        /// On-disk name of a legacy (key version 0) file: hex of the AES-CBC encrypted name, with any path stripped.
        /// New files use a random storage name instead.
        /// </summary>
        public static string GetLegacyStorageName(string fileName) {
            fileName = fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..];

            using Aes aes = AesFactory.CreateFileAes();
            return aes.EncryptCbc(Encoding.UTF8.GetBytes(fileName), aes.IV).ByteArrayToString();
        }

        public static void EnsurePathExists(string folderPath) {
            Directory.CreateDirectory(folderPath);
        }
    }
}
