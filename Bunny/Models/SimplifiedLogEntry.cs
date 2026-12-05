namespace BunnySrv.Models {
    public class SimplifiedLogEntry {
        public required string Time { get; set; }
        public required string ClassName { get; set; }
        public required string Message { get; set; }
        public string Level { get; set; } = string.Empty;

        public bool IsParsed { get; protected set; } = false;
        public string UnparsedLog { get; protected set; } = string.Empty;

        private SimplifiedLogEntry() { }

        public static SimplifiedLogEntry CreateParsed(string time, string className, string message, string unparsedLog = "", string level = "") {
            return new SimplifiedLogEntry() {
                Time = time,
                ClassName = className,
                Message = message,
                Level = level,
                IsParsed = true,
                UnparsedLog = unparsedLog
            };
        }

        public static SimplifiedLogEntry CreateUnparsed(string unparsedLog) {
            return new SimplifiedLogEntry() {
                Time = string.Empty,
                ClassName = string.Empty,
                Message = string.Empty,
                IsParsed = false,
                UnparsedLog = unparsedLog
            };
        }

        public override string ToString() {
            return IsParsed ? $"{Time} [{ClassName}] {Message}" : UnparsedLog;
        }
    }
}