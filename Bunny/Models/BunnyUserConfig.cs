using Bunny.Shared.Extensions;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyUserConfig : IConfig {
        private static readonly ConfigLoader<BunnyUserConfig> _Loader = new("users.cfg");
        private static readonly object _Lock = new();

        [JsonInclude]
        public List<BunnyUser> Users { get; set; } = [];

        public static BunnyUserConfig Load() {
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

        public BunnyUser? GetUser(string userHwid) {
            lock(_Lock) {
                return Users.FirstOrDefault(x => x.Hwid == userHwid);
            }
        }

        public void AddUser(BunnyUser user) {
            lock(_Lock) {
                if(!Users.TryAdd(user, failCondition: x => x.Hwid == user.Hwid)) {
                    throw new Exception($"User '{user.Hwid}' already exists in the configuration!");
                }
            }
        }

        public bool DeleteUser(string userHwid) {
            lock(_Lock) {
                BunnyUser? user = Users.FirstOrDefault(x => x.Hwid == userHwid);
                if(user != null) {
                    Users.Remove(user);
                    return true;
                } else {
                    return false;
                }
            }
        }
    }
}