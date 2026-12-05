using BunnySrv.Utility;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using BunnySrv.Factories;
using BunnySrv.Extensions;

namespace BunnySrv.Models {
    public interface IConfig {
        public void TryCleanConfig();
        public void Save();
    }

    public class ConfigLoader<T>(string configName, string configBasePath = AppConfig.ConfigBasePath) where T : IConfig, new() {
        private static T? _Instance = default;

        public bool IsEncrypted { get; set; } = false;
        public string ConfigName { get; } = configName;
        public string ConfigBasePath { get; } = configBasePath;

        public string ConfigPath {
            get {
                return Path.Combine(ConfigBasePath, ConfigName);
            }
        }

        private byte[] _EncryptionKey = [];
        public byte[] EncryptionKey {
            get {
                if(_EncryptionKey.Length != 32) {
                    _EncryptionKey = AppConfig.FileKey;
                }

                return _EncryptionKey;
            }

            set {
                if(value.Length != 32) {
                    throw new InvalidOperationException("Key length must be 32 bytes");
                }

                _EncryptionKey = value;
            }
        }

        private byte[] _EncryptionIV = [];
        public byte[] EncryptionIV {
            get {
                if(_EncryptionIV.Length != 16) {
                    _EncryptionIV = AppConfig.FileIV;
                }

                return _EncryptionIV;
            }

            set {
                if(value.Length != 16) {
                    throw new InvalidOperationException("IV length must be 16 bytes");
                }

                _EncryptionIV = value;
            }
        }

        public string BackupPath => ConfigPath + ".bak";

        public T LoadConfig() {
            if(_Instance != null) {
                return _Instance;
            }

            MediaFileResolver.EnsurePathExists(ConfigBasePath);

            if(!File.Exists(ConfigPath) && !File.Exists(BackupPath)) {
                return _Instance = new T();
            }

            // Never fall back to an empty config when a file exists: the next save would wipe all data
            foreach(string path in new[] { ConfigPath, BackupPath }.Where(File.Exists)) {
                try {
                    _Instance = JsonSerializer.Deserialize<T>(ReadConfigJson(path)) ?? throw new InvalidDataException("Config is null");
                    _Instance.TryCleanConfig();

                    return _Instance;
                } catch(Exception) { }
            }

            throw new InvalidDataException($"Config '{ConfigPath}' and its backup cannot be read. Restore one of them before starting the server.");
        }

        private string ReadConfigJson(string path) {
            if(IsEncrypted) {
                try {
                    using Aes aes = AesFactory.Create(EncryptionKey, EncryptionIV);
                    return Encoding.UTF8.GetString(aes.DecryptCbc(File.ReadAllBytes(path), aes.IV));
                } catch(CryptographicException) {
                    // Configs written before encryption was enabled are plain JSON
                }
            }

            string json = File.ReadAllText(path);
            JsonDocument.Parse(json).Dispose();

            return json;
        }

        public void SaveConfig() {
            if(_Instance == null) {
                return;
            }

            _Instance.TryCleanConfig();

            MediaFileResolver.EnsurePathExists(ConfigBasePath);
            byte[] cfgBytes = JsonSerializer.SerializeToUtf8Bytes(_Instance);

            if(IsEncrypted) {
                using Aes aes = AesFactory.Create(EncryptionKey, EncryptionIV);
                cfgBytes = aes.EncryptCbc(cfgBytes);
            }

            // Write next to the config and swap it in, so a crash or full disk never leaves a truncated config
            string tmpPath = ConfigPath + ".tmp";
            using(FileStream stream = new(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None)) {
                stream.Write(cfgBytes);
                stream.Flush(flushToDisk: true);
            }

            if(File.Exists(ConfigPath)) {
                File.Copy(ConfigPath, BackupPath, overwrite: true);
            }

            File.Move(tmpPath, ConfigPath, overwrite: true);
        }
    }
}