using Bunny.Shared.Extensions;
using BunnySrv.Models;
using System.Security.Cryptography;

namespace BunnySrv.Factories {
    public static class BunnyLicenseFactory {
        public static BunnyLicense CreateLicense(DateTime? expireTime = null) {
            byte[] licenseIdBytes = RandomNumberGenerator.GetBytes(32);

            return new BunnyLicense() {
                Id = licenseIdBytes.ByteArrayToString(),
                CreateTime = DateTime.Now,
                ExpireTime = expireTime,
            };
        }
    }
}