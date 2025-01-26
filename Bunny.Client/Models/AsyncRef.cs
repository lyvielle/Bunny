namespace Bunny.Models {
    public class AsyncRef<T>(T startValue) {
        protected readonly object _Lock = new();
        protected T _Value = startValue;
        public T Value { 
            get {
                lock(_Lock) {
                    return _Value;
                }
            }

            set {
                lock(_Lock) {
                    _Value = value;
                }
            }
        }
    }
}