namespace Bunny.Models {
    public static class BunnyButtons {
        public static readonly BunnyButton[] Ok = [BunnyButton.Ok];
        public static readonly BunnyButton[] OkCancel = [BunnyButton.Ok, BunnyButton.Cancel];
        public static readonly BunnyButton[] YesNo = [BunnyButton.Yes, BunnyButton.No];
    }

    public class BunnyButton(string message) {
        public static readonly BunnyButton Ok = new("Ok");
        public static readonly BunnyButton Cancel = new("Cancel");
        public static readonly BunnyButton Yes = new("Yes");
        public static readonly BunnyButton No = new("No");

        public string Message { get; } = message;

        public override int GetHashCode() {
            return Message.GetHashCode();
        }

        public override bool Equals(object? obj) {
            return obj is BunnyButton button && button.Message.Equals(Message);
        }
    }
}