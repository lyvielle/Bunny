using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.Shared.Models;
using Bunny.Shared.Requests;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views
{
    [ObservableObject]
    public partial class BunnyPublishBox : FluentWindow {
        public BunnyDisplayContent SelectedMedia { get; }
        public BunnyConnector Connector { get; }

        [ObservableProperty]
        protected string _PublishDateStart = "/";

        public string PublishDateEnd {
            get {
                if(SelectedDate.HasValue) {
                    return SelectedDate.Value.ToString("d");
                } else {
                    return "/";
                }
            }
        }

        [ObservableProperty]
        protected string _AccessId = "/";

        [ObservableProperty]
        protected string _Status = "Not published";

        [ObservableProperty]
        protected bool _IsLoading = false;

        [ObservableProperty]
        protected string _LoadingStatus = string.Empty;

        [ObservableProperty]
        protected string _Link = string.Empty;

        [ObservableProperty]
        protected bool _ServeMediaMimeType = false;

        [ObservableProperty]
        protected bool _ServeMediaFileName = true;

        [ObservableProperty, NotifyPropertyChangedFor(nameof(CanPublish))]
        protected string _Password = string.Empty;

        [ObservableProperty, NotifyPropertyChangedFor(nameof(CanPublish))]
        protected bool _UsePassword = false;

        public bool CanUnpublish {
            get {
                return SelectedMedia.Media.IsPublished;
            }
        }

        public bool CanPublish {
            get {
                return !UsePassword || !CanWritePassword || (CanWritePassword && !string.IsNullOrWhiteSpace(Password));
            }
        }

        protected bool _CanWritePassword = false;
        public bool CanWritePassword {
            get { return _CanWritePassword; }
            set {
                _CanWritePassword = value;
                OnPropertyChanged(nameof(CanPublish));
            }
        }

        public bool CanServeMediaMime {
            get {
                string mimeType = MimeMapper.GetMimeType(Path.GetExtension(SelectedMedia.Media.FileName) ?? string.Empty);
                return mimeType.StartsWith("video") || mimeType.StartsWith("image");
            }
        }

        public bool MediaUpdated { get; protected set; } = false;
        public MediaDescriptor? UpdatedMedia { get; protected set; } = null;

        public BunnyPublishBox(BunnyConnector connector, BunnyDisplayContent selectedMedia) {
            Connector = connector;
            SelectedMedia = selectedMedia;

            CanWritePassword = !SelectedMedia.Media.IsPasswordProtected;
            if(SelectedMedia.Media.IsPublished) {
                if(SelectedMedia.Media.PublicAccessStartTime.HasValue) {
                    PublishDateStart = SelectedMedia.Media.PublicAccessStartTime.Value.ToString("d");
                }

                if(SelectedMedia.Media.PublicAccessEndTime.HasValue) {
                    SelectedDate = SelectedMedia.Media.PublicAccessEndTime.Value;
                }

                UsePassword = SelectedMedia.Media.IsPasswordProtected;
                if(!CanWritePassword) {
                    Password = "//////////";
                }

                ServeMediaMimeType = SelectedMedia.Media.ServeMimeType;
                ServeMediaFileName = SelectedMedia.Media.ServeFileName;

                AccessId = SelectedMedia.Media.PublicAccessId ?? "/";
                Link = $"https://{Constants.BaseUrl}/file?id=" + AccessId;
                Status = "Published";
            }

            Owner = Application.Current.MainWindow;
            InitializeComponent();
        }

        protected DateTime? _SelectedDate = null;
        public DateTime? SelectedDate {
            get { return _SelectedDate; }
            set {
                if(value.HasValue) {
                    value = value.Value.AddHours(23);
                    value = value.Value.AddMinutes(59);

                    if(value < DateTime.Now) {
                        BunnyMessageBox.ShowDialog(
                            "Error",
                            "The expiration date cannot be before today",
                            BunnyButtons.Ok);
                        return;
                    }
                }

                SetProperty(ref _SelectedDate, value);
                OnPropertyChanged(nameof(PublishDateEnd));
            }
        }

        private void OnClearEndDateClicked(object sender, RoutedEventArgs e) {
            SelectedDate = null;
            OnPropertyChanged(nameof(PublishDateEnd));
        }

        [RelayCommand]
        protected void OpenFileInfo() {
            new BunnyFileInfoBox(SelectedMedia.FileInfo).ShowDialog();
        }

        [RelayCommand]
        protected void ResetPassword() {
            Password = string.Empty;
            CanWritePassword = true;
            OnPropertyChanged(nameof(CanWritePassword));
        }

        [RelayCommand]
        protected async Task PublishAsync() {
            if(!CanPublish) {
                return;
            }

            LoadingStatus = "Publishing file...";
            IsLoading = true;
            try {
                await Task.Delay(TimeSpan.FromSeconds(1.5));

                PublishInfoContent publishInfo = new() {
                    FileName = SelectedMedia.Media.FileName,
                    AccessEndTime = SelectedDate,
                    ServeMimeType = ServeMediaMimeType,
                    ServeFileName = ServeMediaFileName,
                    IsPasswordProtected = UsePassword,
                    PasswordHash = CanWritePassword && UsePassword ? passwordBox.Password.ToSHA256Hash() : string.Empty
                };

                BunnyResult<MediaDescriptor> publishResult = await Connector.PublishMediaAsync(publishInfo);
                if(publishResult.Success) {
                    UpdatedMedia = publishResult.Result;
                    MediaUpdated = true;
                } else {
                    BunnyMessageBox.ShowDialog(
                        "Error",
                        "The file could not be published.",
                        BunnyButtons.Ok);
                }

                await Dispatcher.InvokeAsync(Cancel);
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                BunnyMessageBox.ShowDialog(
                    "Error",
                    "An internal error occurred while attempting to publish this file.",
                    BunnyButtons.Ok);
                return;
            } finally {
                IsLoading = false;
            }
        }

        [RelayCommand]
        protected async Task UnpublishAsync() {
            LoadingStatus = "Unpublishing file...";
            IsLoading = true;
            try {
                await Task.Delay(TimeSpan.FromSeconds(1.5));

                BunnyResult<MediaDescriptor> publishResult = await Connector.UnpublishMediaAsync(SelectedMedia.Media.FileName);
                if(publishResult.Success) {
                    UpdatedMedia = publishResult.Result;
                    MediaUpdated = true;
                } else {
                    BunnyMessageBox.ShowDialog(
                        "Error",
                        "The file could not be unpublished.",
                        BunnyButtons.Ok);
                }

                await Dispatcher.InvokeAsync(Cancel);
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                BunnyMessageBox.ShowDialog(
                    "Error",
                    "An internal error occurred while attempting to unpublish this file.",
                    BunnyButtons.Ok);
            } finally {
                IsLoading = false;
            }
        }

        [RelayCommand]
        protected void Cancel() {
            Close();
        }
    }
}
