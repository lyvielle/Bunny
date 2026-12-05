using System.Diagnostics;
using System.Text.RegularExpressions;

namespace BunnySrv.Models {
    public partial class LogParser {
        [GeneratedRegex(@"^(?<Timestamp>\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}\+\d{2}:\d{2})\t(?<Level>\w+)\t\[(?<ClassName>[^\]]+)\]\t\[(?<ThreadId>[^\]]+)\]\t(?<Message>.+)$", RegexOptions.Compiled)]
        private static partial Regex LogRegex();

        public static IReadOnlyList<SimplifiedLogEntry> ParseLogs(string[] logs) {
            var simplifiedLogs = new List<SimplifiedLogEntry>();

            foreach(var log in logs) {
                if(string.IsNullOrWhiteSpace(log)) {
                    continue;
                }

                try {
                    var match = LogRegex().Match(log);
                    if(match.Success) {
                        var timestamp = DateTime.Parse(match.Groups["Timestamp"].Value).ToString("g");
                        var className = match.Groups["ClassName"].Value.Split('.').Last(); // Extract class name without namespace
                        var message = match.Groups["Message"].Value;

                        simplifiedLogs.Add(SimplifiedLogEntry.CreateParsed(timestamp, className, message, unparsedLog: log, level: match.Groups["Level"].Value));

                        continue;
                    }
                } catch(Exception ex) { Debug.WriteLine(ex); }

                simplifiedLogs.Add(SimplifiedLogEntry.CreateUnparsed(log));
            }

            return simplifiedLogs;
        }
    }
}