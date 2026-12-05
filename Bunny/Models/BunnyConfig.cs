using Bunny.Shared.Extensions;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyConfig : IConfig {
        private static readonly ConfigLoader<BunnyConfig> _Loader = new("bunny.cfg") { IsEncrypted = true };
        private static readonly object _Lock = new();

        [JsonInclude]
        public List<BunnyFile> Files { get; set; } = [];
        [JsonInclude]
        public List<BunnyAccessDescriptor> AccessDescriptors { get; set; } = [];

        public static BunnyConfig Load() {
            lock(_Lock) {
                return _Loader.LoadConfig();
            }
        }

        public void Save() {
            lock(_Lock) {
                _Loader.SaveConfig();
            }
        }

        public void TryCleanConfig() {
            try {
                foreach(BunnyAccessDescriptor? accessDescriptor in AccessDescriptors.Where(x => x.IsExpired).ToList()) {
                    if(accessDescriptor == null) {
                        continue;
                    }

                    AccessDescriptors.Remove(accessDescriptor);
                }
            } catch(Exception) { }
        }

        public BunnyFile? GetFile(string fileName) {
            lock(_Lock) {
                return Files.FirstOrDefault(x => x.FileName == fileName);
            }
        }

        /// <summary>
        /// Looks up a file by a name from a request header: the raw name first, then its percent-decoded form.
        /// </summary>
        public BunnyFile? FindFile(string? headerFileName) {
            if(string.IsNullOrEmpty(headerFileName)) {
                return null;
            }

            return GetFile(headerFileName) ?? GetFile(Uri.UnescapeDataString(headerFileName));
        }

        public BunnyFile[] GetFiles() {
            lock(_Lock) {
                return [.. Files];
            }
        }

        /// <summary>
        /// Renames a file in the config only. A legacy file's storage name is pinned first, so nothing moves on disk.
        /// </summary>
        public bool RenameFile(BunnyFile file, string newFileName) {
            lock(_Lock) {
                if(Files.Any(x => x.FileName == newFileName)) {
                    return false;
                }

                file.StorageName ??= Path.GetFileName(file.StoragePath);

                BunnyAccessDescriptor? accessDescriptor = AccessDescriptors.FirstOrDefault(x => x.FileName == file.FileName);
                if(accessDescriptor != null) {
                    accessDescriptor.FileName = newFileName;
                }

                file.FileName = newFileName;
                return true;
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
                if(!Files.TryAdd(file, failCondition: x => x.FileName == file.FileName)) {
                    throw new Exception($"File '{file.FileName}' already exists in the configuration!");
                }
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

        public bool DeleteAccessDescriptor(string fileName) {
            lock(_Lock) {
                BunnyAccessDescriptor? accessDescriptor = AccessDescriptors.FirstOrDefault(x => x.FileName == fileName);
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