using Bunny.Shared.Responses;

namespace BunnySrv.Factories {
    public static class ResponseObjectFactory {
        public static StatusResponse CreateStatusResponse(bool success) {
            return new StatusResponse { Success = success };
        }

        public static FailResponse CreateFailResponse(string reason = "") {
            return new FailResponse { Reason = reason, Success = false };
        }

        public static SessionCreateResponse CreateSessionCreateResponse(string sessionId) {
            return new SessionCreateResponse { SessionId = sessionId, Success = true };
        }

        public static UIDLoginResponse CreateUIDLoginResponse(string uid, string sessionId) {
            return new UIDLoginResponse { UID = uid, SessionId = sessionId, Success = true };
        }
    }
}