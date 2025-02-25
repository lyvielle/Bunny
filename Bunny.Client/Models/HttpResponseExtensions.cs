using System.Net.Http;
using System.Net.Http.Json;

namespace Bunny.Models {
    public enum BunnyFailBehaviour { 
        FailOnErrorCode,
        FailOnDeserializationFailure
    }

    public static class HttpResponseExtensions {
        public record class FailReasonResponse(string Reason);

        public static async Task<BunnyResult> AsBunnyResultAsync(this HttpResponseMessage responseMessage) {
            if(responseMessage.IsSuccessStatusCode) {
                return BunnyResult.CreateSuccessResult();
            } else {
                try {
                    FailReasonResponse? failResponse = await responseMessage.Content.ReadFromJsonAsync<FailReasonResponse>();
                    if(failResponse != null) {
                        return BunnyResult.CreateFailureResult(failResponse.Reason);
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
                } catch(Exception) {  }
            }

            return new BunnyResult<T>() { Success = false, FailReason = (await responseMessage.GetFailReasonAsync()) ?? string.Empty };
        }

        public static async Task<string?> GetFailReasonAsync(this HttpResponseMessage responseMessage) {
            try {
                FailReasonResponse? failResponse = await responseMessage.Content.ReadFromJsonAsync<FailReasonResponse>();
                if(failResponse != null) {
                    return failResponse.Reason;
                }
            } catch(Exception) { }

            return null;
        }
    }
}