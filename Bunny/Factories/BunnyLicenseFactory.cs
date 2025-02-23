using Bunny.Shared.Extensions;
using BunnySrv.Models;

namespace BunnySrv.Factories {
    public static class BunnyLicenseFactory {
        public static BunnyLicense CreateLicense(DateTime? expireTime = null) {
            byte[] licenseIdBytes = new byte[32];
            Random.Shared.NextBytes(licenseIdBytes);

            return new BunnyLicense() {
                Id = licenseIdBytes.ByteArrayToString(),
                CreateTime = DateTime.Now,
                ExpireTime = expireTime,
            };
        }
    }
}