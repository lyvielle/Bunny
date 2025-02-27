using Bunny.Shared.Extensions;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyLicenseConfig : IConfig {
        private static readonly ConfigLoader<BunnyLicenseConfig> _Loader = new("licenses.cfg") { IsEncrypted = true };
        private static readonly object _Lock = new();

        [JsonInclude]
        public List<BunnyLicense> Licenses { get; set; } = [];

        public static BunnyLicenseConfig Load() {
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

        public BunnyLicense? GetLicense(string licenseId) {
            lock(_Lock) {
                return Licenses.FirstOrDefault(x => x.Id == licenseId);
            }
        }

        public void AddLicense(BunnyLicense license) {
            lock(_Lock) {
                if(!Licenses.TryAdd(license, failCondition: x => x.Id == license.Id)) {
                    throw new Exception($"License '{license.Id}' already exists in the configuration!");
                }
            }
        }

        public bool DeleteLicense(string licenseId) {
            lock(_Lock) {
                BunnyLicense? license = Licenses.FirstOrDefault(x => x.Id == licenseId);
                if(license != null) {
                    Licenses.Remove(license);
                    return true;
                } else {
                    return false;
                }
            }
        }
    }
}