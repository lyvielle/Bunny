using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyKeyConfig : IConfig {
        private static readonly ConfigLoader<BunnyKeyConfig> _Loader = new("keys.cfg", configBasePath: AppConfig.KeyFileBasePath) {
            IsEncrypted = true,
            EncryptionKey = AppConfig.ConfigKey,
            EncryptionIV = AppConfig.ConfigIV
        };
        private static readonly object _Lock = new();

        [JsonInclude]
        public byte[] FileKey { get; set; } = [];
        [JsonInclude]
        public byte[] FileIV { get; set; } = [];

        [JsonInclude]
        public byte[] PublicPasswordKey { get; set; } = [];
        [JsonInclude]
        public byte[] PublicPasswordOffset { get; set; } = [];

        [JsonInclude]
        public byte[] MediaKey { get; set; } = [];

        [JsonIgnore]
        public bool IsValid {
            get {
                return FileKey.Length == 32 && FileIV.Length == 16
                    && PublicPasswordKey.Length == 32 && PublicPasswordOffset.Length == 32 && MediaKey.Length == 32;
            }
        }

        public static BunnyKeyConfig Load() {
            lock(_Lock) {
                return _Loader.LoadConfig();
            }
        }

        public void Save() {
            lock(_Lock) {
                _Loader.SaveConfig();
            }
        }

        public void TryCleanConfig() { }
    }
}