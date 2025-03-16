using System.Security.Cryptography;

namespace BunnySrv.Factories {
    public static class AesFactory {
        public static Aes Create(byte[] key, byte[] iv) {
            Aes aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            return aes;
        }

        public static Aes CreateFileAes() {
            return Create(AppConfig.ConfigKey, AppConfig.ConfigIV);
        }
    }
}