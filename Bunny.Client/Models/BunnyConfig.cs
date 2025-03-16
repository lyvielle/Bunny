using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bunny.Models {
    public class BunnyConfig {
        private static BunnyConfig? _Instance = null;
        private static readonly object _Lock = new();

        [JsonIgnore]
        private static string ConfigPath {
            get {
                string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string appName = Path.GetFileNameWithoutExtension(AppDomain.CurrentDomain.FriendlyName);

                string directoryPath = Path.Combine(appDataPath, appName);
                if(!Directory.Exists(directoryPath)) {
                    Directory.CreateDirectory(directoryPath);
                }

                return Path.Combine(directoryPath, "bunny.cfg");
            }
        }

        [JsonPropertyName("serverAddress")]
        public string ServerAddress { get; set; } = "cutebunny.io";
        [JsonPropertyName("serverUploadAddress")]
        public string ServerUploadAddress { get; set; } = "upload.cutebunny.io";

        [JsonPropertyName("lastUploadPath"), JsonInclude]
        public string LastUploadPath { get; set; } = string.Empty;

        [JsonPropertyName("lastDownloadPath"), JsonInclude]
        public string LastDownloadPath { get; set; } = string.Empty;

        [JsonPropertyName("credentialsEmail")]
        public string CredentialsEmail { get; set; } = string.Empty;

        [JsonPropertyName("credentialsToken")]
        public string CredentialsToken { get; set; } = string.Empty;

        [JsonPropertyName("license"), JsonInclude]
        public string LicenseToken { get; set; } = string.Empty;

        [JsonPropertyName("files"), JsonInclude]
        public List<BunnyFileInfo> Files { get; set; } = [];

        public static BunnyConfig Load() {
            lock(_Lock) {
                if(_Instance != null) {
                    return _Instance;
                }

                if(File.Exists(ConfigPath)) {
                    string cfgJson = File.ReadAllText(ConfigPath);
                    return _Instance = JsonSerializer.Deserialize<BunnyConfig>(cfgJson) ?? new BunnyConfig();
                } else {
                    return _Instance ??= new BunnyConfig();
                }
            }
        }

        private static readonly JsonSerializerOptions _JsonSerializerOptions = new() {
            WriteIndented = true,
        };

        public void Save() {
            lock(_Lock) {
                string cfgJson = JsonSerializer.Serialize(this, _JsonSerializerOptions);
                File.WriteAllText(ConfigPath, cfgJson);
            }
        }

        public BunnyFileInfo? GetFile(string fileName) {
            lock(_Lock) {
                return Files.FirstOrDefault(x => x.Media.FileName == fileName);
            }
        }

        public bool DeleteFile(string fileName) {
            lock(_Lock) {
                BunnyFileInfo? file = Files.FirstOrDefault(x => x.Media.FileName == fileName);
                if(file != null) {
                    Files.Remove(file);
                    return true;
                } else {
                    return false;
                }
            }
        }

        public void AddFile(BunnyFileInfo file) {
            lock(_Lock) {
                BunnyFileInfo? tmpFile = Files.FirstOrDefault(x => x.Media.FileName == file.Media.FileName);
                if(tmpFile != null) {
                    throw new Exception($"File '{file.Media.FileName}' already exists in the configuration!");
                }

                Files.Add(file);
            }
        }

        public void AddOrOverwriteFile(BunnyFileInfo file) {
            lock(_Lock) {
                BunnyFileInfo? tmpFile = Files.FirstOrDefault(x => x.Media.FileName == file.Media.FileName);
                if(tmpFile != null) {
                    Files.Remove(tmpFile);
                }

                Files.Add(file);
            }
        }
    }
}