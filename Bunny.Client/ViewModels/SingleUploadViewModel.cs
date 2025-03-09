using Bunny.Models;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using ByteSizeLib;
using LiveChartsCore.Defaults;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using Bunny.Shared.Requests;
using Bunny.Shared.Models;
using Bunny.Extensions;

namespace Bunny.ViewModels
{
    public delegate void SingleUploadSuccessHandler(object sender, BunnyAsyncOperation<UploadContext> uploadContext, MediaDescriptor mediaDescriptor, BunnyConnector connector);
    public delegate void SingleUploadFailHandler(object sender, BunnyAsyncOperation<UploadContext>? uploadContext);
    public delegate void SingleUploadFillingChartDataHandler(object sender, BunnyAsyncOperation<UploadContext> uploadContext);

    public partial class SingleUploadViewModel : ObservableObject, IDisposable {

        public event SingleUploadSuccessHandler? OnSuccess;
        public event SingleUploadFailHandler? OnFail;
        public event SingleUploadFillingChartDataHandler? OnStartFillingChartData;

        [ObservableProperty]
        protected bool _IsLoading = true;

        [ObservableProperty]
        protected string _LoadingStatus = "Loading...";

        [ObservableProperty]
        protected FileInfo _FileInfo;

        [ObservableProperty]
        protected BunnyAsyncOperation<UploadContext>? _Operation = null;

        [ObservableProperty]
        protected string _EstimatedTime = "N/A";
        protected ObservableCollection<DateTimePoint> UploadSpeeds { get; } = [];
        protected Axis CustomAxis { get; }

        public List<ISeries> Series { get; }
        public List<Axis> XAxes { get; }
        public List<Axis> YAxes { get; }

        public DateTime UploadStartTime { get; protected set; } = DateTime.MinValue;
        public DateTime? UploadEndTime { get; protected set; } = null;
        public MediaDescriptor? PublishedMediaDescriptor { get; protected set; } = null;

        protected Dispatcher _Dispatcher;
        protected BunnyConnector _Connector;
        protected bool _OwnsConnector;

        public SingleUploadViewModel(Dispatcher viewDispatcher, FileInfo fileInfo, BunnyConnector? connector = null, bool ownsConnector = false) {
            _Dispatcher = viewDispatcher;
            _FileInfo = fileInfo;
            _OwnsConnector = connector == null || ownsConnector;
            _Connector = connector ?? new();

            CustomAxis = new Axis {
                Labeler = AxisFormatter, // Format as time
                LabelsRotation = 0,
                AnimationsSpeed = TimeSpan.Zero,
                UnitWidth = TimeSpan.FromSeconds(1).Ticks,
                MinStep = TimeSpan.FromSeconds(1).Ticks, 
                MaxLimit = null,
                TextSize = 12,
                NameTextSize = 14,
                ShowSeparatorLines = true,
                IsVisible = true
            };

            Series = [
                new LineSeries<DateTimePoint> {
                    Name = "Upload Speed (MB/s)",
                    Values = UploadSpeeds,
                    Stroke = new SolidColorPaint(SKColor.Parse("#FADBE0"), 2), // Primary color for the line
                    Fill = new SolidColorPaint(SKColor.Parse("#FADBE0").WithAlpha(50), 2), //Primary color for the fill
                    GeometrySize = 3,
                    GeometryStroke = new SolidColorPaint(SKColors.LightGray, 1),
                    LineSmoothness = 1,
                    AnimationsSpeed = TimeSpan.FromMilliseconds(500), // Animation speed
                    EasingFunction = EasingFunctions.CubicOut, // Smooth transitions
                    ScalesYAt = 0,
                    ScalesXAt = 0
                }
            ];

            XAxes = [
                CustomAxis
            ];

            YAxes = [
                new Axis {
                    MinLimit = 0,
                    SharedWith = null,
                    MaxLimit = null,
                    CustomSeparators = null,
                    ShowSeparatorLines = true,
                    IsVisible = true,
                    MinStep = 1,
                    Labeler = value => $"{value:N2} MB/s", // Correct labeler for speed
                    TextSize = 12,
                    NameTextSize = 14
                }
            ];
        }

        private static string AxisFormatter(double date) {
            var secsAgo = (DateTime.Now - new DateTime((long)date)).TotalSeconds;
            return secsAgo < 1
                ? "now"
                : $"{secsAgo:N0}s ago";
        }

        private static double[] GetSeparators() {
            var now = DateTime.Now;
            return [
                now.AddSeconds(-20).Ticks,
                now.AddSeconds(-15).Ticks,
                now.AddSeconds(-25).Ticks,
                now.AddSeconds(-10).Ticks,
                now.AddSeconds(-5).Ticks,
                now.Ticks
            ];
        }
        public async Task InitializeAsync() {
            if(!FileInfo.Exists) {
                await ShowErrorAsync("File does not exist.");
                Environment.Exit(0);
                return;
            }

            try {
                if(!_Connector.IsConnected) {
                    BunnyConfig config = BunnyConfig.Load();
                    if(string.IsNullOrWhiteSpace(config.CredentialsEmail) || string.IsNullOrWhiteSpace(config.CredentialsToken) || string.IsNullOrWhiteSpace(config.LicenseToken)) {
                        BunnyMessageBox.ShowDialog(
                            title: "Error",
                            description: "You are not logged in.\nPlease start Bunny and register or login first.",
                            buttons: BunnyButtons.Ok);

                        OnFail?.Invoke(this, null);
                        return;
                    }

                    var loginResult = await _Connector.LoginAsync(config.LicenseToken, config.CredentialsEmail, config.CredentialsToken);
                    if(loginResult.ShowErrorIfNotSuccessful("Unable to login")) {
                        OnFail?.Invoke(this, null);
                        return;
                    }

                    var connectResult = await _Connector.ConnectAsync();
                    if(connectResult.ShowErrorIfNotSuccessful("Unable to connect to server")) {
                        OnFail?.Invoke(this, null);
                        return;
                    }
                }
#if DEBUG
                var deleteResult = await _Connector.DeleteMediaAsync(FileInfo.Name);
                if(deleteResult.Success) {
                    Debug.WriteLine($"[Debug Logic] Deleted file '{FileInfo.Name}' from server...");
                }
#endif

                Operation = _Connector.CreateUploadMediaOperation(FileInfo);
                Operation.StatusChanged += OnOperationStatusChanged;

                UploadStartTime = DateTime.Now;
                IsLoading = false;

                Operation.Start();

                _ = Task.Run(AddChartDataAsync);
            } catch(Exception ex) {
                await ShowErrorAsync(ex.Message);
            }
        }

        protected bool _InvokedChartDataEvent = false;

        private async Task AddChartDataAsync()  {
            using PeriodicTimer periodicTimer = new(TimeSpan.FromMilliseconds(250));
            do {
                if(Operation == null) {
                    break;
                }

                await RunOnUIThreadAsync(() => {
                    double speedInMBps = ByteSize.FromBytes(Operation.GetFileProgressSpeedValueNow()).MegaBytes;

                    UploadSpeeds.Add(new DateTimePoint(DateTime.Now, Math.Round(speedInMBps, 2)));
                    if(UploadSpeeds.Count > 250) {
                        UploadSpeeds.RemoveAt(0);
                    }

                    CustomAxis.CustomSeparators = GetSeparators();

                    if(Operation.IsOngoing && speedInMBps > 0) {
                        double remainingBytes = Operation.FileSize - Operation.GetFilePositionNow();
                        double remainingMB = ByteSize.FromBytes(remainingBytes).MegaBytes;

                        TimeSpan estimatedTimeSpan = TimeSpan.FromSeconds(remainingMB / speedInMBps);
                        EstimatedTime = FormatTimeSpan(estimatedTimeSpan);
                    }

                    OnPropertyChanged(nameof(Series));
                    if(!_InvokedChartDataEvent) {
                        OnStartFillingChartData?.Invoke(this, Operation);
                        _InvokedChartDataEvent = true;
                    }
                });

                if(!Operation.IsOngoing) {
                    break;
                }
            } while(await periodicTimer.WaitForNextTickAsync());
        }

        private static string FormatTimeSpan(TimeSpan timeSpan) {
            List<string> parts = [];
            if(timeSpan.Hours > 0) {
                parts.Add($"{timeSpan.Hours} hour{(timeSpan.Hours > 1 ? "s" : "")}");
            }

            if(timeSpan.Minutes > 0) {
                parts.Add($"{timeSpan.Minutes} minute{(timeSpan.Minutes > 1 ? "s" : "")}");
            }

            if(timeSpan.Seconds > 0 || parts.Count == 0) {
                parts.Add($"{timeSpan.Seconds} second{(timeSpan.Seconds > 1 ? "s" : "")}");
            }

            return string.Join(" and ", parts);
        }

        private async void OnOperationStatusChanged(BunnyAsyncOperation operation, BunnyStatusType statusType) {
            await RunOnUIThreadAsync(async () => {
                if(statusType == BunnyStatusType.Completed) {
                    EstimatedTime = "N/A";
                    UploadEndTime = DateTime.Now;

                    IsLoading = true;
                    try {

                        PublishInfoContent publishContent = new() {
                            FileName = FileInfo.Name,
                            ServeFileName = true,
                            ServeMimeType = true,
                        };

                        var publishResult = await _Connector.PublishMediaAsync(publishContent);
                        if(publishResult.Success) {
                            await Task.Delay(TimeSpan.FromSeconds(2)); // Bunny loading appreciation

                            PublishedMediaDescriptor = publishResult.Result;
                            OnSuccess?.Invoke(this, Operation!, PublishedMediaDescriptor!, _Connector);
                            
                            return;
                        } else {
                            publishResult.ShowResultMessage();
                        }
                    
                    } catch(Exception ex) {
                        await ShowErrorAsync(ex.Message);
                    } finally {
                        IsLoading = false;
                    }

                    OnFail?.Invoke(this, Operation);

                } else if(statusType == BunnyStatusType.Failed) {
                    EstimatedTime = "N/A";
                    UploadEndTime = DateTime.Now;

                    BunnyMessageBox.ShowDialog(
                        title: "Error",
                        description: "An error occurred while attempting to upload the file.",
                        BunnyButtons.Ok);

                    OnFail?.Invoke(this, Operation);
                }
            });
        }

        [RelayCommand]
        public void CancelUpload() {
            if(Operation == null) {
                return;
            }

            if(!Operation.TrySetCancelled()) {
                if(_OwnsConnector) {
                    _Connector.Close(); // Force shutdown stream
                } else {
                    BunnyMessageBox.ShowDialog(
                        title: "Error",
                        description: "Unable to cancel download",
                        buttons: BunnyButtons.Ok);
                }
            }
        }

        protected async Task ShowErrorAsync(string errorMessage) {
            await RunOnUIThreadAsync(() => {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: errorMessage,
                    buttons: BunnyButtons.Ok);
            });
        }

        protected async Task RunOnUIThreadAsync(Action action) {
            await _Dispatcher.InvokeAsync(action, DispatcherPriority.Send);
        }

        public void Dispose() {
            if(_OwnsConnector) {
                _Connector.Close();
                _Connector.Dispose();
            }

            GC.SuppressFinalize(this);
        }
    }
}