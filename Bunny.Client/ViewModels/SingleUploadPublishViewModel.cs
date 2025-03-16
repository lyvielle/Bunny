using Bunny.Extensions;
using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.Shared.Models;
using Bunny.Shared.Requests;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Bunny.ViewModels {
    public delegate void SingleUploadPublishFinishHandler(object sender, MediaDescriptor mediaDescriptor);

    public partial class SingleUploadPublishViewModel(BunnyConnector connector, BunnyAsyncOperation<UploadContext> uploadOperation, MediaDescriptor mediaDescriptor, Dispatcher viewDispatcher) : ObservableObject {
        public event SingleUploadPublishFinishHandler? OnFinish;

        [ObservableProperty]
        protected bool _IsLoading = false;

        [ObservableProperty]
        protected string _LoadingStatus = "Loading...";

        public string PublishDateEnd {
            get {
                if(SelectedDate.HasValue) {
                    return SelectedDate.Value.ToString("d");
                } else {
                    return string.Empty;
                }
            }
        }

        protected DateTime? _SelectedDate = null;
        public DateTime? SelectedDate {
            get { return _SelectedDate; }
            set {
                if(value.HasValue) {
                    value = value.Value.AddHours(23);
                    value = value.Value.AddMinutes(59);

                    if(value < DateTime.Now) {
                        Dispatcher.Invoke(() => {
                            BunnyMessageBox.ShowDialog(
                            "Error",
                            "The expiration date cannot be before today",
                            BunnyButtons.Ok);
                        });
                        return;
                    }
                }

                SetProperty(ref _SelectedDate, value);
                OnPropertyChanged(nameof(PublishDateEnd));
            }
        }

        public string PublicLink {
            get {
                return MediaDescriptor.IsPasswordProtected
                    ? $"https://{Constants.BaseUrl}/file/protected/access?id=" + MediaDescriptor.PublicAccessId
                    : $"https://{Constants.BaseUrl}/file?id=" + MediaDescriptor.PublicAccessId;
            }
        }

        [ObservableProperty]
        protected bool _ServeMediaMimeType = false;

        [ObservableProperty]
        protected bool _ServeMediaFileName = true;

        [ObservableProperty, NotifyPropertyChangedFor(nameof(CanPublish))]
        protected string _Password = string.Empty;

        [ObservableProperty, NotifyPropertyChangedFor(nameof(CanPublish))]
        protected bool _UsePassword = false;

        public bool CanPublish {
            get {
                return !UsePassword || !string.IsNullOrWhiteSpace(Password);
            }
        }

        public bool CanServeMediaMime {
            get {
                string mimeType = MimeMapper.GetMimeType(Path.GetExtension(MediaDescriptor.FileName) ?? string.Empty);
                return mimeType.StartsWith("video") || mimeType.StartsWith("image");
            }
        }

        public MediaDescriptor MediaDescriptor { get; protected set; } = mediaDescriptor;

        protected BunnyAsyncOperation<UploadContext> UploadOperation { get; } = uploadOperation;
        protected Dispatcher Dispatcher { get; } = viewDispatcher;
        protected BunnyConnector Connector { get; } = connector;

        [RelayCommand]
        protected void ResetPassword() {
            Password = string.Empty;
            OnPropertyChanged(nameof(Password));
        }

        [RelayCommand]
        protected void CopyToClipboard() {
            try {
                Clipboard.SetText(PublicLink, TextDataFormat.UnicodeText);
            } catch(Exception ex) {
                ex.ShowError(message: "Unable to copy link to clipboard", dispatcher: Dispatcher);
            }
        }

        [RelayCommand]
        protected async Task UnpublishMediaAsync() {
            IsLoading = true;
            try {
                var unpublishResult = await Connector.UnpublishMediaAsync(MediaDescriptor.FileName);
                if(unpublishResult.Success) {
                    MediaDescriptor.SetStateToUnpublished();
                    OnFinish?.Invoke(this, MediaDescriptor);
                } else {
                    unpublishResult.ShowResultMessage(message: "Unable to unpublish media.", dispatcher: Dispatcher);
                }
            } catch(Exception ex) {
                ex.ShowError(message: "Unable to unpublish media.", dispatcher: Dispatcher);
            } finally {
                IsLoading = false;
            }
        }

        [RelayCommand]
        protected async Task PublishMediaAsync() {
            IsLoading = true;
            try {
                PublishInfoContent publishContent = new() {
                    FileName = MediaDescriptor.FileName,
                    ServeFileName = ServeMediaFileName,
                    ServeMimeType = ServeMediaMimeType,
                    IsPasswordProtected = UsePassword && !string.IsNullOrWhiteSpace(Password),
                    PasswordHash = UsePassword && !string.IsNullOrWhiteSpace(Password) ? Password.ToSHA256Hash() : string.Empty
                };

                var publishResult = await Connector.PublishMediaAsync(publishContent);
                if(publishResult.Success) {
                    MediaDescriptor = publishResult.Result ?? throw new Exception("No media descriptor content was sent.");
                    OnPropertyChanged(nameof(PublicLink));
                    OnPropertyChanged(nameof(MediaDescriptor));
                    OnPropertyChanged(nameof(MediaDescriptor.IsPasswordProtected));
                } else {
                    publishResult.ShowResultMessage(message: "Unable to publish media.", dispatcher: Dispatcher);
                }
            } catch(Exception ex) {
                ex.ShowError(message: "Unable to publish media.", dispatcher: Dispatcher);
            } finally {
                IsLoading = false;
            }
        }

        [RelayCommand]
        protected void Ok() {
            OnFinish?.Invoke(this, MediaDescriptor);
        }
    }
}