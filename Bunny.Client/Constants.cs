namespace Bunny {
    public static class Constants {
        public const string UserKey = "CEEBF358-392D-426A-BC04-0CF8421E7701-7D7D0D73-5F64-47C9-BB0C-67CD30EBBD9A";
        public const string NotificationAreaTop = "WindowArea";

        public const bool UseDebugUrl = true;
        public const int DebugPort = 49158;

        public static string BaseUrl {
            get {
                return UseDebugUrl 
                    ? $"http://localhost:{DebugPort}/" 
                    : "https://cutebunny.io/"; // CF Proxying
            }
        }

        public static string BaseUploadUrl {
            get {
                return UseDebugUrl 
                    ? $"http://localhost:{DebugPort}/" 
                    : "https://upload.cutebunny.io/"; // CF DNS-Only
            }
        }
    }
}