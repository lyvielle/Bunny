namespace Bunny.Shared.Extensions {
    public static class IEnumerableExtensions {
        public static bool TryAdd<T>(this IList<T> values, T item, Predicate<T> failCondition) {
            if(values.Any(x => failCondition(x))) {
                return false;
            }

            values.Add(item);
            return true;
        }
    }
}