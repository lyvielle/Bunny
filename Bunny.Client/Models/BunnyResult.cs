namespace Bunny.Models {
    public class BunnyResult {
        public static BunnyResult CreateSuccessResult(string reason = "") => new() { Success = true, Reason = reason };
        public static BunnyResult CreateFailureResult(string failReason = "") => new() { Success = false, Reason = failReason };

        public bool Success { get; set; } = false;

        public string Reason { get; set; } = string.Empty;
        public bool HasFailReason {
            get {
                return !Success && HasReason;
            }
        }

        public bool HasReason {
            get {
                return !string.IsNullOrWhiteSpace(Reason);
            }
        }
    }

    public class BunnyResult<T> : BunnyResult {
        public static new BunnyResult<T> CreateSuccessResult(string reason = "") => new() { Success = true, Reason = reason };
        public static new BunnyResult<T> CreateFailureResult(string failReason = "") => new() { Success = false, Reason = failReason };

        public T? Result { get; set; } = default;
    }
}