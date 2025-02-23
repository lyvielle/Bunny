using Bunny.Shared;
using System.Text.Json;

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

        public static T GetHeaderJsonContent<T>(this HttpRequest request, string headerName) {
            return JsonSerializer.Deserialize<T>(request.Headers[headerName][0]!)!;
        }

        public static bool ValidateAuthorizationToken(this HttpRequest request, SecureSessionController sessionController, out UserSession userSession) {
            userSession = null!;
            try {
                string? authToken = request.Headers[HeaderNames.AuthToken].FirstOrDefault();
                if(string.IsNullOrWhiteSpace(authToken)) {
                    return false;
                }

                SecureSession<UserSession>? session = sessionController.GetSession<UserSession>(authToken);
                if(session == null) {
                    return false;
                }

                if(session.IsExpired) {
                    return false;
                }

                userSession = session.GetValue();
                if(!userSession.License.IsValid) {
                    return false;
                }

                if(userSession.User.Blocked) {
                    return false;
                }

                if(request.GetIpAddress() != userSession.SourceAddress) {
                    return false;
                }

                return true;
            } catch(Exception) { }

            return false;
        }
    }
}