using Bunny.Shared.Extensions;
using System.Text.Json.Serialization;

namespace BunnySrv.Models {
    public class BunnyUserConfig : IConfig {
        private static readonly ConfigLoader<BunnyUserConfig> _Loader = new("users.cfg") { IsEncrypted = true };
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

        public BunnyUser[] GetUsersByHWID(string userHwid) {
            lock(_Lock) {
                return [.. Users.Where(x => x.Hwid == userHwid)];
            }
        }

        public BunnyUser? GetUserByUID(string uid) {
            lock(_Lock) {
                return Users.FirstOrDefault(x => x.UserID == uid);
            }
        }

        public BunnyUser? GetUserByEmail(string email) {
            lock(_Lock) {
                return Users.FirstOrDefault(x => string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase));
            }
        }

        public BunnyUser? GetUserByUsername(string username) {
            lock(_Lock) {
                return Users.FirstOrDefault(x => x.Username == username);
            }
        }

        public void AddUser(BunnyUser user) {
            lock(_Lock) {
                if(!Users.TryAdd(user, failCondition: x => string.Equals(x.Email, user.Email, StringComparison.OrdinalIgnoreCase) || x.UserID == user.UserID)) {
                    throw new Exception($"User '{user.Email}' already exists in the configuration!");
                }
            }
        }

        public bool DeleteUserByUID(string uid) {
            lock(_Lock) {
                BunnyUser? user = Users.FirstOrDefault(x => x.UserID == uid);
                if(user != null) {
                    Users.Remove(user);
                    return true;
                } else {
                    return false;
                }
            }
        }

        public bool DeleteUsersByHWID(string userHwid) {
            lock(_Lock) {
                IEnumerable<BunnyUser> users = Users.Where(x => x.Hwid == userHwid);
                if(users.Any()) {
                    foreach(BunnyUser user in users.ToList()) {
                        Users.Remove(user);
                    }
                    return true;
                } else {
                    return false;
                }
            }
        }
    }
}