namespace BunnySrv.Models {
    public class UserSession(string licenseId, string hwid, string sourceAddress) {
        public string LicenseId { get; set; } = licenseId;
        public string Hwid { get; set; } = hwid;
        public string SourceAddress { get; set; } = sourceAddress;
        
        public BunnyLicense License {
            get {
                return BunnyLicenseConfig.Load().GetLicense(LicenseId)!;
            }
        }

        public BunnyUser User {
            get {
                return BunnyUserConfig.Load().GetUser(Hwid)!;
            }
        }
    }
}