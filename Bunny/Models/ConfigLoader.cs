using BunnySrv.Utility;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;

namespace BunnySrv.Models {
    public interface IConfig {
        public void TryCleanConfig();
        public void Save();
    }

    public class ConfigLoader<T>(string configName, string configBasePath = Constants.ConfigBasePath) where T : IConfig, new() {
        private static T? _Instance = default;

        public bool IsEncrypted { get; set; } = false;
        public string ConfigName { get; } = configName;
        public string ConfigBasePath { get; } = configBasePath;

        public string ConfigPath {
            get {
                return Path.Combine(ConfigBasePath, ConfigName);
            }
        }

        public T LoadConfig() {
            if(_Instance != null) {
                return _Instance;
            }

            MediaFileResolver.EnsurePathExists(ConfigBasePath);

            if(File.Exists(ConfigPath)) {
                string cfgJson;
                if(IsEncrypted) {
                    byte[] cfgBytes = File.ReadAllBytes(ConfigPath);
                    try {
                        using Aes aes = Aes.Create();
                        aes.Key = Constants.FileKey;
                        aes.IV = Constants.FileIV;

                        cfgBytes = aes.DecryptCbc(cfgBytes, aes.IV);
                        cfgJson = Encoding.UTF8.GetString(cfgBytes);
                    } catch(Exception) {
                        try {
                            cfgJson = File.ReadAllText(ConfigPath);
                            JsonDocument.Parse(cfgJson);
                        } catch(Exception) {
                            return _Instance ??= new T();
                        }
                    }
                } else {
                    cfgJson = File.ReadAllText(ConfigPath);
                }

                _Instance = JsonSerializer.Deserialize<T>(cfgJson) ?? new T();
                _Instance.TryCleanConfig();

                return _Instance;
            } else {
                return _Instance ??= new T();
            }
        }

        public void SaveConfig() {
            if(_Instance == null) {
                return;
            }

            _Instance.TryCleanConfig();

            MediaFileResolver.EnsurePathExists(ConfigBasePath);
            string cfgJson = JsonSerializer.Serialize(_Instance);

            if(IsEncrypted) {
                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                byte[] cfgBytes = Encoding.UTF8.GetBytes(cfgJson);
                cfgBytes = aes.EncryptCbc(cfgBytes, aes.IV);

                File.WriteAllBytes(ConfigPath, cfgBytes);
            } else {
                File.WriteAllText(ConfigPath, cfgJson);
            }
        }
    }
}