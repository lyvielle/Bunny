using Bunny.Shared.Extensions;
using BunnySrv.Models;
using System.Security.Cryptography;

namespace BunnySrv.Factories {
    public static class BunnyUserFactory {
        public static bool TryCreateUser(string username, string email, string plainPassword, string hwid, PrivilegeLevel privilegeLevel, out BunnyUser user) {
            string uid = RandomNumberGenerator.GetBytes(16).ByteArrayToString();

            BunnyUserConfig config = BunnyUserConfig.Load();
            while(config.GetUserByUID(uid) != null) {
                uid = RandomNumberGenerator.GetBytes(16).ByteArrayToString();
            }

            user = new BunnyUser() {
                UserID = uid,
                Username = username,
                Email = email,
                Hwid = hwid,
                PrivilegeLevel = privilegeLevel,
                RegisterTime = DateTime.Now,
                Blocked = false
            };

            return user.TrySetPlainPassword(plainPassword);
        }
    }
}