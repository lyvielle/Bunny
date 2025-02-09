namespace BunnySrv {
    public static class Constants {
        public const string UserKey = "CEEBF358-392D-426A-BC04-0CF8421E7701-7D7D0D73-5F64-47C9-BB0C-67CD30EBBD9A";
        public static readonly byte[] FileKey = [ 0x6d, 0xa7, 0xd7, 0x3a, 0x36, 0xa8, 0x94, 0x69, 0x99, 0x2f, 0x04, 0x6e, 0x23, 0xf9, 0x90, 0xb1, 0xa4, 0xee, 0x84, 0x90, 0x3b, 0xcb, 0x1d, 0x1c, 0x60, 0x9d, 0xbc, 0x59, 0x69, 0xe9, 0xf9, 0xab ];
        public static readonly byte[] FileIV = [ 0xd3, 0xeb, 0x9e, 0xa4, 0xe9, 0x83, 0x7e, 0x34, 0xcd, 0x48, 0x29, 0x67, 0x62, 0xc1, 0x27, 0x6f ];

        public const string MediaBasePath = "./content/media/";
        public const string ConfigBasePath = "./content/cfg/";
        public const string TmpBasePath = "./content/tmp/";
        public const string AvatarBasePath = "./content/avatar/";

        public const string CurrentDomain = "cutebunny.io";
        public static readonly string[] TrustedDomains = [
            "cutebunny.de", "cutebunny.io", "cutebunny.net", "upload.cutebunny.io"
            ]; 
    }
}