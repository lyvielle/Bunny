using Bunny.Shared.Extensions;
using System.Security.Cryptography;
using System.Text;

namespace BunnySrv.Utility {
    public class MediaFileResolver : IDisposable {
        protected readonly Aes _Aes;

        public MediaFileResolver() { 
            _Aes = Aes.Create();
            _Aes.Key = Constants.FileKey;
            _Aes.IV = Constants.FileIV;

            EnsurePathExists(Constants.MediaBasePath);
        }

        public string GetEncryptedFileName(string fileName) {
            if(fileName.Contains('/')) {
                fileName = fileName[(fileName.LastIndexOf('/') + 1)..];
            }

            if(fileName.Contains('\\')) {
                fileName = fileName[(fileName.LastIndexOf('\\') + 1)..];
            }

            return EncryptFileName(fileName);
        }

        public string ResolveEncryptedFileName(string fileName) {
            if(fileName.Contains('/')) {
                fileName = fileName[(fileName.LastIndexOf('/') + 1)..];
            }

            if(fileName.Contains('\\')) {
                fileName = fileName[(fileName.LastIndexOf('\\') + 1)..];
            }

            return DecryptFileName(fileName);
        }

        protected string EncryptFileName(string fileName) {
            byte[] fileNameBytes = Encoding.UTF8.GetBytes(fileName);
            byte[] encryptedName = _Aes.EncryptCbc(fileNameBytes, _Aes.IV);
            return encryptedName.ByteArrayToString();
        }

        public static void EnsurePathExists(string folderPath) {
            if(!Directory.Exists(folderPath)) {
                Directory.CreateDirectory(folderPath);
            }
        }

        protected string DecryptFileName(string fileName) {
            byte[] encryptedName = fileName.HexStringToByteArray();
            byte[] fileNameBytes = _Aes.DecryptCbc(encryptedName, _Aes.IV);

            return Encoding.UTF8.GetString(fileNameBytes);
        }

        private bool _Disposed = false;
        public void Dispose() {
            if(!_Disposed) {
                _Aes.Dispose();
                _Disposed = true;
            }
        }

        ~MediaFileResolver() {
            Dispose();    
        }
    }
}