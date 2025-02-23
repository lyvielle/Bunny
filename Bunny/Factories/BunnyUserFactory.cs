using BunnySrv.Models;

namespace BunnySrv.Factories {
    public static class BunnyUserFactory {
        public static BunnyUser CreateUser(string username, string hwid, PrivilegeLevel privilegeLevel) {
            return new BunnyUser() {
                Username = username,
                Hwid = hwid,
                PrivilegeLevel = privilegeLevel,
                RegisterTime = DateTime.Now,
                Blocked = false
            };
        }
    }
}