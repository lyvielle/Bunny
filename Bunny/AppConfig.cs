using BunnySrv.Models;

namespace BunnySrv {
    public static class AppConfig {
        public static readonly byte[] ConfigKey = [0x98, 0xC3, 0x53, 0x7A, 0x25, 0x56, 0xBB, 0xC2, 0x24, 0x81, 0xBD, 0xF0, 0x10, 0x3C, 0xC4, 0xF4, 0x9C, 0xF0, 0x9E, 0x7F, 0xFC, 0xA6, 0x52, 0x12, 0xBF, 0xEE, 0xAA, 0xC5, 0x87, 0xC4, 0xF7, 0x7B];
        public static readonly byte[] ConfigIV = [0x40, 0x47, 0xB3, 0x3A, 0x2A, 0x70, 0xFE, 0xE2, 0x42, 0x24, 0x4A, 0xEE, 0xFA, 0x08, 0x0E, 0xB2];

        public static byte[] FileKey {
            get {
                return BunnyKeyConfig.Load().FileKey;
            }
        }

        public static byte[] FileIV {
            get {
                return BunnyKeyConfig.Load().FileIV;
            }
        } 

        public static byte[] MediaKey {
            get {
                return BunnyKeyConfig.Load().MediaKey;
            }
        }

        public static byte[] PublicPasswordUserKey {
            get {
                return BunnyKeyConfig.Load().PublicPasswordKey;
            }
        }
        public static byte[] PublicPasswordOffset {
            get {
                return BunnyKeyConfig.Load().PublicPasswordOffset;
            }
        } 

        public const string MediaBasePath = "./content/media/";
        public const string ConfigBasePath = "./content/cfg/";
        public const string TmpBasePath = "./content/tmp/";
        public const string StaticFileBasePath = "./content/static/";
        public const string LogBasePath = "./log/";
        public const string WellKnownBasePath = "./wwwroot/.well-known/";

        public const string AdminOnceBasePath = "./content/";
        public const string KeyFileBasePath = "./content/keys/";

        private static string? _CurrentDomain = null;
        public static string CurrentDomain {
            get {
                if(string.IsNullOrWhiteSpace(_CurrentDomain)) {
                    throw new Exception("Current domain not set");
                }

                return _CurrentDomain;
            }

            set {
                if(!string.IsNullOrWhiteSpace(_CurrentDomain)) {
                    throw new Exception("Current domain can only be set once");
                }

                if(string.IsNullOrWhiteSpace(value)) {
                    throw new Exception("Current domain cannot be null or whitespace");
                }

                _CurrentDomain = value;
            }
        }

        private static string[] _TrustedDomains = [];
        public static string[] TrustedDomains {
            get {
                if(_TrustedDomains.Length == 0) {
                    throw new Exception("No trusted domains supplied");
                }

                return _TrustedDomains;
            }

            set {
                if(_TrustedDomains.Length != 0) {
                    throw new Exception("Trusted domains can only be set once");
                }

                if(value.Length == 0) {
                    throw new Exception("Trusted domains cannot be empty");
                }

                _TrustedDomains = value;
            }
        }

        public static bool UseHttps { get; set; } = true;
        public static bool UseCert { get; set;} = true;

        public const string CookieSecureDownloadSessionId = "secure-dl-session-id";
        public const string CookieUserSessionId = "user-session-id";
        public const string CookieWebUserSessionId = "web-user-session-id";
    }
}