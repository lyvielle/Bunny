using Bunny.Shared.Extensions;
using BunnySrv.Models;
using System.Security.Cryptography;

namespace BunnySrv.Factories {
    public static class BunnyUserFactory {
        public static bool TryCreateUser(string username, string email, string plainPassword, string hwid, PrivilegeLevel privilegeLevel, out BunnyUser user) {
            byte[] buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
            string uid = buffer.ByteArrayToString();

            BunnyUserConfig config = BunnyUserConfig.Load();
            while(config.GetUserByUID(uid) != null) {
                buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
                uid = buffer.ByteArrayToString();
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