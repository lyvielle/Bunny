using Bunny.Shared;
using BunnySrv.Models;
using System.Text.Json;

namespace BunnySrv.Extensions {
    public static class RequestExtensions {
        public static string GetDomain(this HttpRequest request) {


            if(!request.Host.HasValue) {
                return AppConfig.CurrentDomain;
            } else {
#if DEBUG
                if(request.Host.Value.StartsWith("localhost")) {
                    return request.Host.Value;
                }
#endif
                return AppConfig.TrustedDomains.Contains(request.Host.Value, StringComparer.InvariantCultureIgnoreCase)
                    ? request.Host.Value
                    : AppConfig.CurrentDomain;
            }
        }

        public static string GetProtocol(this HttpRequest request) {
            if(request.Headers.TryGetValue("X-Forwarded-Proto", out var forwardedProto)) {
                return forwardedProto.ToString();
            }

            if(!string.IsNullOrEmpty(request.Scheme)) {
                return request.Scheme;
            }

            return "http";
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

        public static bool ValidateDesktopAuthorizationToken(this HttpRequest request, SecureSessionController sessionController, out DesktopUserSession userSession) {
            userSession = null!;
            try {
                string? authToken = request.Headers[HeaderNames.AuthToken].FirstOrDefault();
                if(string.IsNullOrWhiteSpace(authToken)) {
                    return false;
                }

                SecureSession<DesktopUserSession>? session = sessionController.GetSession<DesktopUserSession>(authToken);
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

        public static bool ValidateWebAuthorizationToken(this HttpRequest request, SecureSessionController sessionController, out WebUserSession userSession) {
            userSession = null!;
            try {
                string? sourceAddress = request.GetIpAddress();
                if(string.IsNullOrWhiteSpace(sourceAddress)) {
                    return false;
                }

                string? userAgent = request.Headers.UserAgent.FirstOrDefault();
                if(string.IsNullOrWhiteSpace(userAgent)) {
                    return false;
                }

                string? sessionId = request.Cookies[AppConfig.CookieWebUserSessionId];
                if(string.IsNullOrWhiteSpace(sessionId)) {
                    return false;
                }

                SecureSession<WebUserSession>? webSession = sessionController.GetSession<WebUserSession>(sessionId);
                if(webSession == null) {
                    return false;
                }

                userSession = webSession.GetValue();
                if(userSession.SourceAddress != sourceAddress || userSession.Client != userAgent) {
                    return false;
                }

                return true;
            } catch(Exception) { }

            return false;
        }
    }
}