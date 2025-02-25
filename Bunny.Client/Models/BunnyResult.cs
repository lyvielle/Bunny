namespace Bunny.Models {
    public class BunnyResult {
        public static BunnyResult CreateSuccessResult() => new() { Success = true };
        public static BunnyResult CreateFailureResult(string failReason = "") => new() { Success = false, FailReason = failReason };

        public bool Success { get; set; } = false;

        public string FailReason { get; set; } = string.Empty;
        public bool HasFailReason {
            get {
                return !string.IsNullOrWhiteSpace(FailReason);
            }
        }
    }

    public class BunnyResult<T> : BunnyResult {
        public T? Result { get; set; } = default;
    }
}