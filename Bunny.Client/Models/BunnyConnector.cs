using Bunny.Shared;
using Bunny.Shared.Models;
using Bunny.Shared.Requests;
using Bunny.Shared.Responses;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bunny.Models {
    public partial class BunnyConnector : ObservableObject, IDisposable {
        protected const int ChunkSize = 4000000; // 4Mb

        [ObservableProperty]
        protected bool _IsConnected = false;

        public string? AuthToken { get; protected set; } = null;
        public string? LicenseToken { get; protected set; } = null;

        private static string? _HwidToken = null;
        protected static string HwidToken {
            get {
                return _HwidToken ??= HwidGenerator.GetCurrentHwid();
            }
        }

        protected HttpClient _HttpClient = CreateHttpClient(Constants.BaseUrl, null);
        protected CancellationTokenSource _TokenSource = new();

        protected CancellationToken DisposeToken {
            get {
                return _TokenSource.Token;
            }
        }

        protected static HttpClient CreateHttpClient(string baseUrl, string? authToken) {
            return new() {
                BaseAddress = new Uri(baseUrl),
                DefaultRequestHeaders = {
                    { HeaderNames.AuthToken, authToken ?? string.Empty }
                },
#if !DEBUG
                Timeout = TimeSpan.FromSeconds(10)
#else
                Timeout = Timeout.InfiniteTimeSpan
#endif
            };
        }

        public async Task<BunnyResult> ConnectAsync() {
            try {
                using HttpResponseMessage responseMessage = await _HttpClient.GetAsync("api/ping").ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    Thread refreshThread = new(async () => await RefreshAuthTokenAsync());
                    refreshThread.Start();
                    return new BunnyResult() { Success = IsConnected = true };
                } else {
                    return new BunnyResult() { Success = IsConnected = false };
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult() { Success = IsConnected = false };
            }
        }

        protected async Task RefreshAuthTokenAsync() {
            try {
                using HttpClient httpClient = CreateHttpClient(Constants.BaseUrl, AuthToken);
                using PeriodicTimer periodicTimer = new(TimeSpan.FromMinutes(45));

                while(await periodicTimer.WaitForNextTickAsync(DisposeToken)) {
                    Debug.WriteLine("Requesting auth-token time extension...");

                    
                    using HttpResponseMessage responseMessage = await httpClient.PostAsync("api/license/extend", null, DisposeToken);
                    if(responseMessage.IsSuccessStatusCode) {
                        Debug.WriteLine("Auth token successfully extended");
                    } else {
                        Debug.WriteLine("Unable to extend auth-token, app may become dysfunctional");
                    }
                }
            } catch(Exception) { Debug.WriteLine("Cancelling refresh token loop"); }
        }

        public async Task<BunnyResult> LoginAsync(string licenseToken, string email, string password) {
            try {
                if(string.IsNullOrWhiteSpace(licenseToken)) {
                    return new BunnyResult() { Success = false };
                }

                LicenseToken = licenseToken;

                LoginRequestContent requestContent = new() {
                    Email = email,
                    Password = password,
                    Hwid = HwidToken,
                    LicenseId = LicenseToken
                };

                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/license/login") {
                    Headers = {
                        { HeaderNames.ContentNames.LoginContent, JsonSerializer.Serialize(requestContent) }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage).ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    UIDLoginResponse? session = await responseMessage.Content.ReadFromJsonAsync<UIDLoginResponse>();
                    if(session == null || !session.Success) {
                        return new BunnyResult() { Success = false };
                    }

                    AuthToken = session.SessionId;

                    _HttpClient.DefaultRequestHeaders.Remove(HeaderNames.AuthToken);
                    _HttpClient.DefaultRequestHeaders.Add(HeaderNames.AuthToken, AuthToken);

                    return new BunnyResult() { Success = true };
                } else {
                    return new BunnyResult() { Success = false };
                }

            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult() { Success = false };
            }
        }

        public async Task<BunnyResult> RegisterAsync(string licenseToken, string username, string email, string password) {
            try {
                if(string.IsNullOrWhiteSpace(licenseToken)) {
                    return new BunnyResult() { Success = false };
                }

                LicenseToken = licenseToken;
                
                RegisterRequestContent requestContent = new() {
                    Username = username,
                    Email = email,
                    Password = password,
                    LicenseId = licenseToken,
                    Hwid = HwidToken
                };

                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/license/register") {
                    Headers = {
                        { HeaderNames.ContentNames.RegisterContent, JsonSerializer.Serialize(requestContent) }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage).ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    SessionCreateResponse? session = await responseMessage.Content.ReadFromJsonAsync<SessionCreateResponse>();
                    if(session == null || !session.Success) {
                        return new BunnyResult() { Success = false };
                    }

                    AuthToken = session.SessionId;

                    _HttpClient.DefaultRequestHeaders.Remove(HeaderNames.AuthToken);
                    _HttpClient.DefaultRequestHeaders.Add(HeaderNames.AuthToken, AuthToken);

                    return new BunnyResult() { Success = true };
                } else {
                    return new BunnyResult() { Success = false };
                }

            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult() { Success = false };
            }
        }

        /// <summary>
        /// Fetches all media
        /// </summary>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<BunnyResult<MediaDescriptor[]>> GetMediaAsync() {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            try {
                List<MediaDescriptor>? mediaDescriptor = await _HttpClient.GetFromJsonAsync<List<MediaDescriptor>>("api/read").ConfigureAwait(false);
                if(mediaDescriptor == null) {
                    return new BunnyResult<MediaDescriptor[]>() {
                        Success = false
                    };
                }

                return new BunnyResult<MediaDescriptor[]>() {
                    Result = [.. mediaDescriptor],
                    Success = true
                };
            } catch(Exception ex) {
                Debug.WriteLine(ex);

                return new BunnyResult<MediaDescriptor[]>() {
                    Success = false
                };
            }
        }

        /// <summary>
        /// Deletes a specific media
        /// </summary>
        /// <param name="mediaName"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<BunnyResult> DeleteMediaAsync(string mediaName) {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            try {
                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/delete") {
                    Headers = {
                        { "File-Name", mediaName }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage).ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    return new BunnyResult() {
                        Success = true
                    };
                } else {
                    return new BunnyResult() {
                        Success = false
                    };
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult() {
                    Success = false
                };
            }
        }

        /// <summary>
        /// Publishes a specific media to the public
        /// </summary>
        /// <param name="mediaName"></param>
        /// <param name="accessEndTime"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<BunnyResult<MediaDescriptor>> PublishMediaAsync(PublishInfoContent publishInfo) {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            try {
                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/publish") {
                    Headers = {
                        { "Publish-Info", JsonSerializer.Serialize(publishInfo) }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage).ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    MediaDescriptor? mediaDescriptor = await responseMessage.Content.ReadFromJsonAsync<MediaDescriptor>();
                    if(mediaDescriptor == null) {
                        return new BunnyResult<MediaDescriptor>() {
                            Success = false
                        };
                    } else {
                        return new BunnyResult<MediaDescriptor>() {
                            Success = true,
                            Result = mediaDescriptor
                        };
                    }
                } else {
                    return new BunnyResult<MediaDescriptor>() {
                        Success = false
                    };
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult<MediaDescriptor>() {
                    Success = false
                };
            }
        }

        /// <summary>
        /// Unpublishes a specific media from the public
        /// </summary>
        /// <param name="mediaName"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<BunnyResult<MediaDescriptor>> UnpublishMediaAsync(string mediaName) {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            try {
                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/unpublish") {
                    Headers = {
                        { "File-Name", mediaName }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage).ConfigureAwait(false);
                if(responseMessage.StatusCode == HttpStatusCode.OK) {
                    MediaDescriptor? mediaDescriptor = await responseMessage.Content.ReadFromJsonAsync<MediaDescriptor>();
                    if(mediaDescriptor == null) {
                        return new BunnyResult<MediaDescriptor>() {
                            Success = false
                        };
                    } else {
                        return new BunnyResult<MediaDescriptor>() {
                            Success = true,
                            Result = mediaDescriptor
                        };
                    }
                } else {
                    return new BunnyResult<MediaDescriptor>() {
                        Success = false
                    };
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                return new BunnyResult<MediaDescriptor>() {
                    Success = false
                };
            }
        }

        /// <summary>
        /// Downloads a specific media to a specific path
        /// </summary>
        /// <param name="mediaDescriptor"></param>
        /// <param name="downloadDestination"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public BunnyAsyncOperation<DownloadContext> CreateDownloadMediaOperation(MediaDescriptor mediaDescriptor, string downloadDestination) {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            DownloadContext downloadContext = new(mediaDescriptor, new FileInfo(downloadDestination));
            BunnyAsyncOperation<DownloadContext> asyncOperation = new(downloadContext, DownloadMediaAsyncInternal, mediaDescriptor.FileName);

            return asyncOperation;
        }

        private async Task DownloadMediaAsyncInternal(BunnyAsyncOperation<DownloadContext> operationHandle) {
            DownloadContext context = operationHandle.Context;

            try {
                using HttpRequestMessage requestMessage = new(HttpMethod.Get, "api/download") {
                    Headers = {
                        { "File-Name", context.DownloadFile.FileName }
                    }
                };

                using HttpResponseMessage responseMessage = await _HttpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                if(responseMessage.StatusCode != HttpStatusCode.OK) {
                    operationHandle.TrySetCancelled();
                }

                if(!responseMessage.Headers.TryGetValues("File-Size", out var headerValues) || !headerValues.Any()
                    || !long.TryParse(headerValues.First(), out long fileSize)) {
                    throw new Exception("Missing File-Size header value from server response!");
                }

                if(context.LocalFile.Exists) {
                    context.LocalFile.Delete();
                    context.LocalFile.Refresh();
                }

                operationHandle.EnableFileOperationStatistics(context.DownloadFile.FileSize, 0);
                operationHandle.UpdateProgress(0);

                long totalReadSize = 0;

                using FileStream writeStream = context.LocalFile.Create();
                using Stream contentStream = await responseMessage.Content.ReadAsStreamAsync();
                while(true) {
                    if(operationHandle.IsCancelled) {
                        return;
                    }

                    byte[] buffer = new byte[ChunkSize];
                    int readSize = await contentStream.ReadAsync(buffer);

                    if(readSize == 0) {
                        await writeStream.FlushAsync();

                        context.LocalFile.Refresh();
                        operationHandle.UpdateProgress(100);
                        operationHandle.UpdateFilePosition(context.LocalFile.Length);

                        operationHandle.TrySetCompleted();

                        break;
                    }

                    await writeStream.WriteAsync(buffer.AsMemory(0, readSize));

                    totalReadSize += readSize;
                    double pos = Math.Round(100D * ((double)totalReadSize / fileSize));

                    operationHandle.UpdateProgress(pos);
                    operationHandle.UpdateFilePosition(totalReadSize);
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                operationHandle.TrySetFailed("Internal server error");

                if(File.Exists(context.LocalFile.FullName)) {
                    File.Delete(context.LocalFile.FullName);
                    context.LocalFile.Refresh();
                }
            }
        }

        /// <summary>
        /// Uploads a specific media
        /// </summary>
        /// <param name="fileInfo"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public BunnyAsyncOperation<UploadContext> CreateUploadMediaOperation(FileInfo fileInfo) {
            if(!IsConnected) {
                throw new InvalidOperationException("Connector is not connected!");
            }

            MediaDescriptor mediaDescriptor = new() {
                FileName = fileInfo.Name,
                FileSize = fileInfo.Length,
                UploadTime = DateTime.MinValue
            };

            UploadContext uploadContext = new(mediaDescriptor, fileInfo);
            BunnyAsyncOperation<UploadContext> asyncOperation = new(uploadContext, UploadMediaAsyncInternal, fileInfo.Name);

            return asyncOperation;
        }

        private async Task UploadMediaAsyncInternal(BunnyAsyncOperation<UploadContext> operationHandle) {
            using CancellationTokenSource tokenSource = new();

            try {
                UploadContext context = operationHandle.Context;

                using FileStream fStream = context.LocalFile.OpenRead();
                using StreamContent streamContent = new(fStream);

                using MultipartFormDataContent formContent = new() {
                    { streamContent, "file", context.LocalFile.Name }
                };

                AsyncRef<bool> keepTracking = new(true);

                static async Task trackProgressAsync(FileStream fStream, BunnyAsyncOperation<UploadContext> operationHandle, AsyncRef<bool> keepTracking, CancellationTokenSource tokenSource) {
                    try {
                        long previousPos = -1;
                        bool ranOnce = false;

                        do {
                            if(ranOnce && operationHandle.IsCancelled) { // Cancel upload if operation is set to cancelled
                                if(!tokenSource.IsCancellationRequested) {
                                    await tokenSource.CancelAsync();
                                }

                                break;
                            }

                            double pos = Math.Round(100D * ((double)fStream.Position / fStream.Length));
                            if(pos != previousPos && !(operationHandle.IsCancelled || operationHandle.IsFailed)) {
                                operationHandle.UpdateProgress(pos);
                                operationHandle.UpdateFilePosition(fStream.Position);
                            }

                            ranOnce = true;
                            await Task.Delay(100);
                        } while(keepTracking.Value && !operationHandle.IsFailed);
                    } catch(Exception) { }
                }

                operationHandle.EnableFileOperationStatistics(operationHandle.Context.LocalFile.Length, 0);
                operationHandle.UpdateProgress(0);

                new Task(async () => await trackProgressAsync(fStream, operationHandle, keepTracking, tokenSource)).Start();
                using HttpRequestMessage requestMessage = new(HttpMethod.Post, "api/upload") {
                    Content = formContent,
                    Headers = {
                        { "File-Size", context.LocalFile.Length.ToString() }
                    }
                };

                using HttpClient httpClient = CreateHttpClient(Constants.BaseUploadUrl, AuthToken);
                httpClient.Timeout = Timeout.InfiniteTimeSpan;

                using HttpResponseMessage responseMessage = await httpClient.SendAsync(requestMessage, tokenSource.Token);
                if(responseMessage.StatusCode != HttpStatusCode.OK) {
                    try {
                        FailReason? failReason = await responseMessage.Content.ReadFromJsonAsync<FailReason>();
                        if(failReason != null && !string.IsNullOrWhiteSpace(failReason.Reason)) {
                            operationHandle.TrySetFailed(failReason.Reason);
                        } else {
                            operationHandle.TrySetFailed("Internal server error");
                        }
                    } catch(Exception) { operationHandle.TrySetFailed("Internal server error"); }

                    try {
                        tokenSource.Cancel();
                    } catch(Exception) { }

                    keepTracking.Value = false;
                } else {
                    keepTracking.Value = false;

                    context.UploadFile.UploadTime = DateTime.Now;
                    context.LocalFile.Refresh();

                    operationHandle.UpdateProgress(100);
                    operationHandle.UpdateFilePosition(context.LocalFile.Length);

                    operationHandle.TrySetCompleted();
                }
            } catch(Exception ex) {
                if(!tokenSource.IsCancellationRequested) {
                    tokenSource.Cancel();
                }

                Debug.WriteLine(ex);
                operationHandle.TrySetFailed("Internal server error");
            }
        }

        /// <summary>
        /// Releases all resources, equivalent to Dispose
        /// </summary>
        public void Close() {
            IsConnected = false;
            Dispose();
        }

        private bool _IsDisposed = false;
        public void Dispose() {
            if(!_IsDisposed) {
                _TokenSource.Cancel();
                _TokenSource.Dispose();

                _HttpClient.CancelPendingRequests();
                _HttpClient.Dispose();

                GC.SuppressFinalize(this);
                _IsDisposed = true;
            }
        }

        ~BunnyConnector() {
            Dispose();
        }

    }
}