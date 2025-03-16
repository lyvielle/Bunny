namespace BunnySrv.Extensions {
    public  static class RandomExtensions {
        public static byte[] GetBytes(this Random random, int length) {
            byte[] bytes = new byte[length];
            random.NextBytes(bytes);

            return bytes;
        }
    }
}