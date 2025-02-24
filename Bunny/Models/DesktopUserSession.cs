namespace BunnySrv.Models {
    public class WebUserSession(string hwid, string uid, string sourceAddress, string client) {
        public string Hwid { get; set; } = hwid;
        public string Uid { get; set; } = uid; 
        public string SourceAddress { get; set; } = sourceAddress;
        public string Client { get; set; } = client;

        public BunnyUser User {
            get {
                return BunnyUserConfig.Load().GetUserByUID(Uid)!;
            }
        }
    }
    public class DesktopUserSession(string licenseId, string uid, string hwid, string sourceAddress) {
        public string LicenseId { get; set; } = licenseId;
        public string Hwid { get; set; } = hwid;
        public string Uid { get; set; } = uid;
        public string SourceAddress { get; set; } = sourceAddress;
        
        public BunnyLicense License {
            get {
                return BunnyLicenseConfig.Load().GetLicense(LicenseId)!;
            }
        }

        public BunnyUser User {
            get {
                return BunnyUserConfig.Load().GetUserByUID(Uid)!;
            }
        }
    }
}