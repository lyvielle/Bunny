using Bunny.Shared.Extensions;
using System.Diagnostics;
using System.Security.Cryptography;

namespace BunnySrv.Models {
    public class SecureSession {
        protected readonly object _Lock = new();

        public DateTime CreateTime { get; } = DateTime.UtcNow;
        public TimeSpan AliveTime { get; set; } = TimeSpan.FromMinutes(30);

        public required string SessionId { get; set; }
        public required bool SingleResolve { get; set; }
        public int ResolveCount { get; set; } = 0;

        public bool IsExpired {
            get {
                return AliveTime != Timeout.InfiniteTimeSpan && DateTime.UtcNow - CreateTime > AliveTime;
            }
        }

        protected object? SessionValue { get; set; } = null;
        public object? GetValue() {
            lock(_Lock) {
                return SessionValue;
            }
        }

        public void SetValue(object? value) {
            lock(_Lock) {
                SessionValue = value;
            }
        }
    }

    public class SecureSession<T> : SecureSession {
        public new T GetValue() {
            lock(_Lock) {
                return (T)SessionValue!;
            }
        }

        public void SetValue(T value) {
            lock(_Lock) {
                base.SetValue(value);
            }
        }
    }

    public class SecureSessionController : IDisposable {
        public readonly object _Lock = new();
        protected readonly List<SecureSession> _Sessions = [];

        protected CancellationToken _Token;
        protected CancellationTokenSource _TokenSource;

        public SecureSessionController() {
            _TokenSource = new();
            _Token = _TokenSource.Token;

            new Thread(async () => await CleanUpSessionsAsync().ConfigureAwait(true)).Start();
        }

        protected async Task CleanUpSessionsAsync() {
            try {
                using PeriodicTimer timer = new(TimeSpan.FromMinutes(1));
                while(await timer.WaitForNextTickAsync(_Token)) {
                    foreach(string sessionId in GetSessionIds()) {
                        if(!ValidateSessionValidity(sessionId, out _, out _, out _) && Debugger.IsAttached) {
                            Debug.WriteLine("Automatically disposing session id " + sessionId);
                        }
                        
                    }
                }
            } catch(Exception) { }
        }

        public SecureSession CreateSession(bool singleResolve) {
            lock(_Lock) {
                SecureSession session = new() {
                    SessionId = GenerateSessionId(),
                    SingleResolve = singleResolve,
                };

                _Sessions.Add(session);
                return session;
            }
        }

        public SecureSession CreateSession(bool singleResolve, TimeSpan sessionTime) {
            lock(_Lock) {
                SecureSession session = new() {
                    SessionId = GenerateSessionId(),
                    SingleResolve = singleResolve,
                    AliveTime = sessionTime
                };

                _Sessions.Add(session);
                return session;
            }
        }

        public SecureSession<T> CreateSession<T>(T value, bool singleResolve) {
            lock(_Lock) {
                SecureSession<T> session = new() {
                    SessionId = GenerateSessionId(),
                    SingleResolve = singleResolve,
                };

                session.SetValue(value);

                _Sessions.Add(session);
                return session;
            }
        }

        public SecureSession<T> CreateSession<T>(T value, bool singleResolve, TimeSpan sessionTime) {
            lock(_Lock) {
                SecureSession<T> session = new() {
                    SessionId = GenerateSessionId(),
                    SingleResolve = singleResolve,
                    AliveTime = sessionTime
                };

                session.SetValue(value);

                _Sessions.Add(session);
                return session;
            }
        }

        /// <summary>
        /// Keeps a session alive for at least <paramref name="aliveTime"/> from now. Never shortens it.
        /// </summary>
        public bool ExtendSession(string sessionId, TimeSpan aliveTime) {
            lock(_Lock) {
                SecureSession? session = _Sessions.FirstOrDefault(x => x.SessionId == sessionId);
                if(session == null || session.IsExpired || session.AliveTime == Timeout.InfiniteTimeSpan) {
                    return session != null && !session.IsExpired;
                }

                TimeSpan newAliveTime = DateTime.UtcNow - session.CreateTime + aliveTime;
                if(newAliveTime > session.AliveTime) {
                    session.AliveTime = newAliveTime;
                }

                return true;
            }
        }

        public int DestroySessions<T>(Predicate<T> selector) {
            lock(_Lock) {
                return _Sessions.RemoveAll(x => x is SecureSession<T> session && selector(session.GetValue()));
            }
        }

        public SecureSession? GetSession(string sessionId) {
            lock(_Lock) {
                SecureSession? session = _Sessions.FirstOrDefault(x => x.SessionId == sessionId);
                if(session != null) {
                    if(session.SingleResolve || session.IsExpired) {
                        _Sessions.Remove(session);
                    }

                    if(!session.IsExpired) {
                        session.ResolveCount++;
                    }
                }

                return session != null && !session.IsExpired ? session : null;
            }
        }

        public SecureSession<T>? GetSession<T>(string sessionId) {
            lock(_Lock) {
                SecureSession<T>? session = _Sessions.OfType<SecureSession<T>>().FirstOrDefault(x => x.SessionId == sessionId);
                if(session != null) {
                    if(session.SingleResolve || session.IsExpired) {
                        _Sessions.Remove(session);
                    }

                    if(!session.IsExpired) {
                        session.ResolveCount++;
                    }
                }

                return session != null && !session.IsExpired ? session : null;
            }
        }

        public SecureSession<T>? GetSession<T>(Predicate<SecureSession<T>> selector) {
            lock(_Lock) {
                SecureSession<T>? session = _Sessions.OfType<SecureSession<T>>().FirstOrDefault(x => selector(x));
                if(session != null) {
                    if(session.SingleResolve || session.IsExpired) {
                        _Sessions.Remove(session);
                    }

                    if(!session.IsExpired) {
                        session.ResolveCount++;
                    }
                }

                return session != null && !session.IsExpired ? session : null;
            }
        }

        public bool ValidateSessionValidity(string sessionId, out DateTime creationTime, out DateTime? expiryTime, out int resolveCount) {
            lock(_Lock) {
                creationTime = DateTime.MinValue;
                expiryTime = null;
                resolveCount = -1;

                SecureSession? session = _Sessions.FirstOrDefault(x => x.SessionId == sessionId);
                if(session != null) {
                    if(session.IsExpired) {
                        _Sessions.Remove(session);
                    } else {
                        creationTime = session.CreateTime;
                        expiryTime = session.AliveTime == Timeout.InfiniteTimeSpan || session.AliveTime == TimeSpan.MaxValue 
                            ? null 
                            : session.CreateTime.Add(session.AliveTime);
                        resolveCount = session.ResolveCount;
                    }
                }

                return session != null && !session.IsExpired;
            }
        }

        public string[] GetSessionIds() {
            lock(_Lock) {
                return _Sessions.Select(x => x.SessionId).ToArray();
            }
        }

        public bool DestroySession(string sessionId) {
            SecureSession? sessionInfo = GetSession(sessionId);
            if(sessionInfo == null) {
                return false;
            }

            return DestroySession(sessionInfo);
        }

        public bool DestroySession(SecureSession sessionInfo) {
            lock(_Lock) {
                return _Sessions.Remove(sessionInfo);
            }
        }

        protected static string GenerateSessionId() {
            return RandomNumberGenerator.GetBytes(32).ByteArrayToString();
        }

        public void Dispose() {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected volatile bool _IsDisposed = false;
        protected virtual void Dispose(bool disposing) {
            ObjectDisposedException.ThrowIf(disposing && _IsDisposed, this);
            if(!_IsDisposed) {
                _TokenSource.Cancel();
                _TokenSource.Dispose();
                _IsDisposed = true;
            }
        }

        ~SecureSessionController() {
            Dispose(false);
        }
    }
}