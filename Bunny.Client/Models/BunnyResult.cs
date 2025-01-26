namespace Bunny.Models {
    public class BunnyResult {
        public bool Success { get; set; } = false;
    }
    
    public class BunnyResult<T> : BunnyResult {
        public T? Result { get; set; } = default;
    }
}