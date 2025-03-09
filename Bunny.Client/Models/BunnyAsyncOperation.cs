using ByteSizeLib;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bunny.Models {
    public class BunnyAsyncOperationComparer : IComparer<BunnyAsyncOperation> {
        public static readonly BunnyAsyncOperationComparer Instance = new();

        public int Compare(BunnyAsyncOperation? x, BunnyAsyncOperation? y) {
            if(x == null) {
                if(y == null) {
                    return 0;
                }

                return -1;
            } else if(y == null) {
                return 1;
            }

            if(x.IsOngoing && !y.IsOngoing) {
                return 1;
            } else if(!x.IsOngoing && y.IsOngoing) {
                return -1;
            }

            if(x.IsFailed && !y.IsFailed) {
                return -1;
            } else if(!x.IsFailed && y.IsFailed) {
                return -1;
            }

            if(x.IsCancelled && !y.IsCancelled) {
                return -1;
            } else if(y.IsCancelled) {
                return 1;
            }

            if(x.Context.OperationType == BunnyOperationType.Upload && y.Context.OperationType == BunnyOperationType.Download) {
                return 1;
            } else if(x.Context.OperationType == BunnyOperationType.Download && y.Context.OperationType == BunnyOperationType.Upload) {
                return -1;
            }

            return x.CreationTime < y.CreationTime ? 1 : -1;
        }
    }

    public partial class BunnyAsyncOperation : ObservableObject {
        public delegate void BunnyProgressChangedEventHandler(BunnyAsyncOperation operation, double progress);
        public delegate void BunnyStatusChangedEventHandler(BunnyAsyncOperation operation, BunnyStatusType statusType);

        public event BunnyProgressChangedEventHandler? ProgressChanged;
        public event BunnyStatusChangedEventHandler? StatusChanged;

        [ObservableProperty]
        protected string _Name;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOngoing))]
        protected BunnyStatusType _Status = BunnyStatusType.NotStarted;

        [ObservableProperty]
        protected double _Progress = 0d;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOngoing))]
        protected bool _IsCompleted = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOngoing))]
        protected bool _IsCancelled = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOngoing))]
        protected bool _IsFailed = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(FileSizeStr))]
        protected long _FileSize = -1;
        protected long _FilePosition = -1;

        [ObservableProperty]
        protected string _FileProgressSpeed = "N/A";

        [ObservableProperty]
        protected double _FileProgressSpeedValue = 0;

        [ObservableProperty]
        protected string _FailReason = string.Empty;

        protected TimeSpan? _ElapsedTime = null;

        public string ElapsedTime {
            get {
                if(!StartTime.HasValue || !_ElapsedTime.HasValue) {
                    return "00:00:00";
                }

                return _ElapsedTime.Value.ToString(@"hh\:mm\:ss");
            }
        }
        
        public DateTime CreationTime { get; }
        public DateTime? StartTime { get; protected set; } = null;
        public DateTime? EndTime { get; protected set; } = null;

        public string FileSizeStr {
            get {
                if(FileSize != -1) {
                    var byteSize = ByteSize.FromBytes(FileSize);
                    return $"{Math.Round(byteSize.LargestWholeNumberDecimalValue, 2)}{byteSize.LargestWholeNumberDecimalSymbol}";
                } else {
                    return "N/A";
                }
            }
        }

        public string ProgressSizeStr {
            get {
                if(_FilePosition != -1) {
                    var byteSize = ByteSize.FromBytes(_FilePosition);
                    return $"{Math.Round(byteSize.LargestWholeNumberDecimalValue, 2)}{byteSize.LargestWholeNumberDecimalSymbol}";
                } else {
                    return "N/A";
                }
            }
        }
        
        public bool IsOngoing {
            get {
                return !IsCompleted && !IsFailed && !IsCancelled && Status != BunnyStatusType.NotStarted;
            }
        }

        public BunnyContext Context { get; }

        protected readonly Func<BunnyAsyncOperation, Task> _Operation;
        protected readonly object _Lock = new();

        public BunnyAsyncOperation(BunnyContext context, Func<BunnyAsyncOperation, Task> operation, string name) {
            Name = name;
            Context = context;
            CreationTime = DateTime.Now;

            _Operation = operation;
        }

        public void UpdateProgress(double progress) {
            lock(_Lock) {
                Progress = progress;
                InvokeProgressChanged(this, Progress);
            }
        }

        public void UpdateFilePosition(long position) {
            _FilePosition = position;
        }

        public void EnableFileOperationStatistics(long fileSize, long position) {
            FileSize = fileSize;
            _FilePosition = position;

            new Thread(async () => await TrackFileStatisticsAsync().ConfigureAwait(true)).Start();
        }

        protected virtual async Task TrackFileStatisticsAsync() {
            long position = _FilePosition;

            using PeriodicTimer timer = new(TimeSpan.FromSeconds(1));
            while(await timer.WaitForNextTickAsync()) {
                if(IsCancelled || IsFailed || IsCompleted) {
                    FileProgressSpeed = "/";
                    OnPropertyChanged(nameof(ProgressSizeStr));
                    break;
                }

                long newPosition = _FilePosition;
                long difference = newPosition - position;

                ByteSize byteSize = ByteSize.FromBytes(difference);
                FileProgressSpeed = $"{Math.Round(byteSize.LargestWholeNumberDecimalValue, 2)}{byteSize.LargestWholeNumberDecimalSymbol} / s";
                FileProgressSpeedValue = difference;

                position = newPosition;
                OnPropertyChanged(nameof(ProgressSizeStr));
            }
        }

        protected readonly object _NowLock = new();

        public string GetFileProgressSpeedNow() {
            lock(_NowLock) {
                if(FileProgressSpeedValue == 0) {
                    ByteSize byteSize = ByteSize.FromBytes(_FilePosition);
                    return $"{Math.Round(byteSize.LargestWholeNumberDecimalValue, 2)}{byteSize.LargestWholeNumberDecimalSymbol} / s";
                } else {
                    return FileProgressSpeed;
                }
            }
        }

        public double GetFileProgressSpeedValueNow() {
            lock(_NowLock) {
                if(FileProgressSpeedValue == 0) {
                    return _FilePosition;
                } else {
                    return FileProgressSpeedValue;
                }
            }
        }

        public double GetFilePositionNow() {
            lock(_NowLock) {
                return _FilePosition;
            }
        }

        protected virtual async Task TrackTimeAsync() {
            using PeriodicTimer timer = new(TimeSpan.FromSeconds(1));
            while(await timer.WaitForNextTickAsync()) {
                if(IsCancelled || IsFailed || IsCompleted) {
                    if(!StartTime.HasValue) {
                        _ElapsedTime = TimeSpan.Zero;
                    } else {
                        _ElapsedTime = DateTime.Now - StartTime.Value;
                    }

                    OnPropertyChanged(nameof(ElapsedTime));
                    break;
                }

                if(!StartTime.HasValue) {
                    _ElapsedTime = TimeSpan.Zero;
                } else {
                    _ElapsedTime = DateTime.Now - StartTime.Value;
                }

                OnPropertyChanged(nameof(ElapsedTime));
            }
        }

        public bool TrySetCompleted() {
            lock(_Lock) {
                if(IsCancelled || IsFailed || IsCompleted) {
                    return false;
                }

                Status = BunnyStatusType.Completed;
                IsCompleted = true;

                EndTime = DateTime.Now;
                InvokeStatusChanged(this, Status);
                OnPropertyChanged(nameof(EndTime));
                return true;
            }
        }

        public bool TrySetFailed(string failReason) {
            lock(_Lock) {
                if(IsCompleted || IsCancelled || IsFailed) {
                    return false;
                }

                FailReason = failReason;
                Status = BunnyStatusType.Failed;
                IsFailed = true;

                EndTime = DateTime.Now;
                InvokeStatusChanged(this, Status);
                OnPropertyChanged(nameof(EndTime));
                return true;
            }
        }

        public bool TrySetCancelled() {
            lock(_Lock) {
                if(IsCompleted || IsFailed || IsCancelled) {
                    return false;
                }

                Status = BunnyStatusType.Cancelled;
                IsCancelled = true;

                EndTime = DateTime.Now;
                InvokeStatusChanged(this, Status);
                OnPropertyChanged(nameof(EndTime));
                return true;
            }
        }

        public virtual void Start() {
            StartTime = DateTime.Now;
            Status = BunnyStatusType.Started;

            InvokeStatusChanged(this, Status);
            OnPropertyChanged(nameof(StartTime));

            new Thread(async () => await TrackTimeAsync().ConfigureAwait(true)).Start();
            Task.Run(() => _Operation(this));
        }

        protected void InvokeProgressChanged(BunnyAsyncOperation sender, double progress) {
            ProgressChanged?.Invoke(sender, progress);
        }

        protected void InvokeStatusChanged(BunnyAsyncOperation sender, BunnyStatusType status) {
            StatusChanged?.Invoke(sender, status);
        }
    }

    public partial class BunnyAsyncOperation<T>(T context, Func<BunnyAsyncOperation<T>, Task> operation, string name) : BunnyAsyncOperation(context, null!, name) where T : BunnyContext {
        public new T Context { get; } = context;

        protected new readonly Func<BunnyAsyncOperation<T>, Task> _Operation = operation;
        public override void Start() {
            StartTime = DateTime.Now;
            Status = BunnyStatusType.Started;
            InvokeStatusChanged(this, Status);
            OnPropertyChanged(nameof(StartTime));

            new Thread(async () => await TrackTimeAsync().ConfigureAwait(true)).Start();
            Task.Run(() => _Operation(this));
        }
    }
}