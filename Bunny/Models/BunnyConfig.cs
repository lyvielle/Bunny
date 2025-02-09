using BunnySrv.Utility;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyFile {
        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public long FileSize { get; set; } = -1;
        [JsonInclude]
        public DateTime UploadTime { get; set; } = DateTime.MinValue;
    }

    public class BunnyAccessDescriptor {
        [JsonInclude]
        public string FileName { get; set; } = string.Empty;
        [JsonInclude]
        public DateTime? AccessStartTime { get; set; } = null;
        [JsonInclude]
        public DateTime? AccessEndTime { get; set; } = null;

        [JsonInclude]
        public string AccessId { get; set; } = string.Empty;

        [JsonInclude]
        public bool ServeMediaMimeType { get; set;} = false;

        public static BunnyAccessDescriptor Create(string fileName, DateTime? accessEndTime, bool serveMediaMimeType) {
            byte[] buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
            string accessId = MediaFileResolver.ByteArrayToString(buffer);

            BunnyConfig config = BunnyConfig.Load();
            while(config.GetAccessDescriptorByAccessId(accessId) != null) {
                buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
                accessId = MediaFileResolver.ByteArrayToString(buffer);
            }

            return new BunnyAccessDescriptor() {
                FileName = fileName,
                AccessStartTime = DateTime.Now,
                AccessEndTime = accessEndTime,
                AccessId = accessId,
                ServeMediaMimeType = serveMediaMimeType
            };
        }

        [JsonIgnore]
        public BunnyFile? File {
            get {
                return BunnyConfig.Load().GetFile(FileName);
            }
        }

        [JsonIgnore]
        public bool IsExpired {
            get {
                return File == null || (AccessEndTime.HasValue && DateTime.Now > AccessEndTime.Value);
            }
        }
    }

    public class BunnyConfig {
        private static BunnyConfig? _Instance = null;
        private static readonly object _Lock = new();

        [JsonInclude]
        public List<BunnyFile> Files { get; set; } = [];
        [JsonInclude]
        public List<BunnyAccessDescriptor> AccessDescriptors { get; set; } = [];

        public static BunnyConfig Load() {
            lock(_Lock) {
                if(_Instance != null) {
                    return _Instance;
                }

                MediaFileResolver.EnsurePathExists(Constants.ConfigBasePath);
                string configPath = Path.Combine(Constants.ConfigBasePath, "bunny.cfg");

                if(File.Exists(configPath)) {
                    using Aes aes = Aes.Create();
                    aes.Key = Constants.FileKey;
                    aes.IV = Constants.FileIV;

                    byte[] cfgBytes = File.ReadAllBytes(configPath);
                    cfgBytes = aes.DecryptCbc(cfgBytes, aes.IV);

                    string cfgJson = Encoding.UTF8.GetString(cfgBytes);
                    
                    _Instance = JsonSerializer.Deserialize<BunnyConfig>(cfgJson) ?? new BunnyConfig();
                    _Instance.TryCleanConfig();

                    return _Instance;
                } else {
                    return _Instance ??= new BunnyConfig();
                }
            }
        }

        private void TryCleanConfig() {
            try {
                foreach(BunnyAccessDescriptor? accessDescriptor in AccessDescriptors.Where(x => x.IsExpired).ToList()) {
                    if(accessDescriptor == null) {
                        continue;
                    }

                    AccessDescriptors.Remove(accessDescriptor);
                }
            } catch(Exception) { }
        }

        public void Save() {
            lock(_Lock) {
                TryCleanConfig();

                MediaFileResolver.EnsurePathExists(Constants.ConfigBasePath);
                string configPath = Path.Combine(Constants.ConfigBasePath, "bunny.cfg");

                using Aes aes = Aes.Create();
                aes.Key = Constants.FileKey;
                aes.IV = Constants.FileIV;

                string cfgJson = JsonSerializer.Serialize(this);
                byte[] cfgBytes = Encoding.UTF8.GetBytes(cfgJson);
                cfgBytes = aes.EncryptCbc(cfgBytes, aes.IV);

                File.WriteAllBytes(configPath, cfgBytes);
            }
        }

        public BunnyFile? GetFile(string fileName) {
            lock(_Lock) {
                return Files.FirstOrDefault(x => x.FileName == fileName);
            }
        }

        public bool DeleteFile(string fileName) {
            lock(_Lock) {
                BunnyFile? file = Files.FirstOrDefault(x => x.FileName == fileName);
                if(file != null) {
                    Files.Remove(file);
                    return true;
                } else {
                    return false;
                }
            }
        }

        public void AddFile(BunnyFile file) {
            lock(_Lock) {
                BunnyFile? tmpFile = Files.FirstOrDefault(x => x.FileName == file.FileName);
                if(tmpFile != null) {
                    throw new Exception($"File '{file.FileName}' already exists in the configuration!");
                }

                Files.Add(file);
            }
        }

        public BunnyAccessDescriptor? GetAccessDescriptorByFileName(string fileName) {
            lock(_Lock) {
                return AccessDescriptors.FirstOrDefault(x => x.FileName == fileName);
            }
        }

        public BunnyAccessDescriptor? GetAccessDescriptorByAccessId(string accessId) {
            lock(_Lock) {
                return AccessDescriptors.FirstOrDefault(x => x.AccessId == accessId);
            }
        }

        public bool DeleteAccessDescriptor(string accessDescriptorName) {
            lock(_Lock) {
                BunnyAccessDescriptor? accessDescriptor = AccessDescriptors.FirstOrDefault(x => x.FileName == accessDescriptorName);
                if(accessDescriptor != null) {
                    AccessDescriptors.Remove(accessDescriptor);
                    return true;
                } else {
                    return false;
                }
            }
        }

        public bool DeleteAccessDescriptor(BunnyAccessDescriptor accessDescriptor) {
            lock(_Lock) {
                return AccessDescriptors.Remove(accessDescriptor);
            }
        }

        public void AddAccessDescriptor(BunnyAccessDescriptor accessDescriptor) {
            lock(_Lock) {
                BunnyAccessDescriptor? tmpAccessDescriptor = AccessDescriptors.FirstOrDefault(x => x.FileName == accessDescriptor.FileName);
                if(tmpAccessDescriptor != null) {
                    throw new Exception($"AccessDescriptor '{accessDescriptor.FileName}' already exists in the configuration!");
                }

                AccessDescriptors.Add(accessDescriptor);
            }
        }

        public void ReplaceAccessDescriptor(string accessDescriptorName, BunnyAccessDescriptor accessDescriptor) {
            lock(_Lock) {
                BunnyAccessDescriptor? tmpAccessDescriptor = AccessDescriptors.FirstOrDefault(x => x.FileName == accessDescriptor.FileName);
                if(tmpAccessDescriptor != null) {
                    AccessDescriptors.Remove(tmpAccessDescriptor);
                }

                AccessDescriptors.Add(accessDescriptor);
            }
        }
    }
}