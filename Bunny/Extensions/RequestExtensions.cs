using Bunny.Shared;
using BunnySrv.Models;
using System.Net;
using System.Net.Sockets;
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

        /// <summary>
        /// Client address. Forwarding headers are only honored when the direct peer is a local proxy
        /// (loopback or private network, e.g. nginx or the docker gateway), otherwise anyone could fake them.
        /// </summary>
        public static string? GetIpAddress(this HttpRequest request) {
            IPAddress? remoteAddress = request.HttpContext.Connection.RemoteIpAddress;
            if(remoteAddress == null || IsTrustedProxy(remoteAddress)) {
                string? realIp = request.Headers["X-Real-IP"].FirstOrDefault();
                if(!string.IsNullOrWhiteSpace(realIp)) {
                    return realIp.Trim();
                }

                string? forwardedFor = request.Headers["X-Forwarded-For"].FirstOrDefault();
                if(!string.IsNullOrWhiteSpace(forwardedFor)) {
                    return forwardedFor.Split(',')[0].Trim();
                }
            }

            return remoteAddress?.ToString();
        }

        public static bool IsTrustedProxy(IPAddress address) {
            if(address.IsIPv4MappedToIPv6) {
                address = address.MapToIPv4();
            }

            if(IPAddress.IsLoopback(address)) {
                return true;
            }

            if(address.AddressFamily == AddressFamily.InterNetwork) {
                byte[] b = address.GetAddressBytes();
                return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
            }

            return address.IsIPv6UniqueLocal || address.IsIPv6LinkLocal;
        }

        /// <summary>
        /// Adds the File-Size and File-Name headers. Non-ASCII names are percent-encoded, since raw
        /// non-ASCII header values make Kestrel throw.
        /// </summary>
        public static void AddFileHeaders(this HttpResponse response, string fileName, long fileSize) {
            response.Headers[HeaderNames.FileSize] = fileSize.ToString();
            response.Headers[HeaderNames.FileName] = fileName.All(c => c >= 0x20 && c < 0x7F) ? fileName : Uri.EscapeDataString(fileName);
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

        public static bool IsAdmin(this HttpRequest request, SecureSessionController sessionController, out WebUserSession userSession) {
            return request.ValidateWebAuthorizationToken(sessionController, out userSession)
                && userSession.User?.PrivilegeLevel == PrivilegeLevel.Admin
                && !userSession.User.Blocked;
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