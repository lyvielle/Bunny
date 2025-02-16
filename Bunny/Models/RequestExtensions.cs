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

        public static string? GetIpAddress(this HttpRequest request) {
            string ipAddress = string.Empty;
            if(request.Headers.TryGetValue("X-Real-IP", out var values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                return ipAddress;
            }

            if(request.Headers.TryGetValue("X-Forwarded-For", out values) && values.Count > 0) {
                ipAddress = values[0] ?? string.Empty;
            }

            if(!string.IsNullOrEmpty(ipAddress)) {
                string[] parts = ipAddress.Split(',');
                if(parts.Length > 0) {
                    ipAddress = parts[0];
                }

                return ipAddress;
            }

            return request?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
        }
    }
}