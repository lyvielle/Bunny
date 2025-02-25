namespace Bunny {
    public static class Constants {
        public const string NotificationAreaTop = "WindowArea";

        public const bool UseDebugUrl = false;
        public const int DebugPort = 49154;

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