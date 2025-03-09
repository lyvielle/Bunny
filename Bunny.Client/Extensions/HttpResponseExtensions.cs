using System.Net.Http;
using System.Net.Http.Json;
using Bunny.Models;

namespace Bunny.Extensions {
    public enum BunnyFailBehaviour {
        FailOnErrorCode,
        FailOnDeserializationFailure
    }

    public static class HttpResponseExtensions {
        public record class ReasonResponse(string Reason);

        public static async Task<BunnyResult> AsBunnyResultAsync(this HttpResponseMessage responseMessage) {
            if(responseMessage.IsSuccessStatusCode) {
                return BunnyResult.CreateSuccessResult();
            } else {
                try {
                    ReasonResponse? reasonResponse = await responseMessage.Content.ReadFromJsonAsync<ReasonResponse>();
                    if(reasonResponse != null) {
                        return BunnyResult.CreateFailureResult(reasonResponse.Reason);
                    }
                } catch(Exception) { }

                return BunnyResult.CreateFailureResult();
            }
        }

        public static async Task<BunnyResult<T>> AsBunnyResultAsync<T>(this HttpResponseMessage responseMessage, BunnyFailBehaviour failBehaviour = BunnyFailBehaviour.FailOnErrorCode) {
            if(responseMessage.IsSuccessStatusCode) {
                try {
                    T? resultObject = await responseMessage.Content.ReadFromJsonAsync<T>();
                    if(resultObject != null || failBehaviour != BunnyFailBehaviour.FailOnDeserializationFailure) {
                        return new BunnyResult<T> {
                            Success = true,
                            Result = resultObject
                        };
                    }
                } catch(Exception) { }
            }

            return new BunnyResult<T>() { Success = false, Reason = await responseMessage.GetFailReasonAsync() ?? string.Empty };
        }

        public static async Task<string?> GetFailReasonAsync(this HttpResponseMessage responseMessage) {
            try {
                ReasonResponse? failResponse = await responseMessage.Content.ReadFromJsonAsync<ReasonResponse>();
                if(failResponse != null) {
                    return failResponse.Reason;
                }
            } catch(Exception) { }

            return null;
        }
    }
}