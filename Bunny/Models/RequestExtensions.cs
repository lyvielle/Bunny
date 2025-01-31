namespace BunnySrv.Models {
    public static class RequestExtensions {
        public static string GetDomain(this HttpRequest request) {
            if(!request.Host.HasValue) {
                return Constants.CurrentDomain;
            } else {
#if DEBUG
                if(request.Host.Value.StartsWith("localhost")) {
                    return request.Host.Value;
                }
#endif

                return Constants.TrustedDomains.Contains(request.Host.Value, StringComparer.InvariantCultureIgnoreCase)
                    ? request.Host.Value
                    : Constants.CurrentDomain;
            }
        }
    }
}