using Bunny.Extensions;
using Bunny.Models;
using Bunny.Shared.Models;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace Bunny.ViewModels {
    public partial class MediaViewModel : ObservableObject {
        protected ObservableCollection<BunnyDisplayContent> _Media = [];
        public ObservableCollection<BunnyDisplayContent> Media {
            get { return _Media; }
            set {
                SetProperty(ref _Media, value);

                UpdateMediaView();
                OnPropertyChanged(nameof(MediaView));
            }
        }

        protected readonly object _MediaLock = new();
        public ICollectionView MediaView { get; set; }
        private void UpdateMediaView() {
            lock(_MediaLock) {
                MediaView = CollectionViewSource.GetDefaultView(_Media);
                MediaView.Filter = (obj) => {
                    if(string.IsNullOrWhiteSpace(FilterText)) {
                        return true;
                    }

                    if(obj is BunnyDisplayContent displayContent) {
                        return displayContent.Media.FileName.Contains(FilterText, StringComparison.InvariantCultureIgnoreCase);
                    }

                    return false;
                };
            }
        }

        [ObservableProperty]
        protected ObservableCollection<BunnyAsyncOperation> _Operations = [];

        protected string _FilterText = string.Empty;
        public string FilterText {
            get { return _FilterText; }
            set {
                SetProperty(ref _FilterText, value);
                lock(_MediaLock) {
                    MediaView.Refresh();
                }
            }
        }

        protected readonly Dispatcher _Dispatcher;
        protected readonly BunnyConnector _Connector;
        protected readonly BunnyConfig _Config = BunnyConfig.Load();

        public MediaViewModel(Dispatcher dispatcher, BunnyConnector connector) {
            _Dispatcher = dispatcher;
            _Connector = connector;

            MediaView = CollectionViewSource.GetDefaultView(Media);
            UpdateMediaView();
            OnPropertyChanged(nameof(MediaView));
        }


        private BunnyFileInfo GetOrCreateFileInfo(MediaDescriptor mediaDescriptor) {
            BunnyFileInfo? fileInfo = _Config.GetFile(mediaDescriptor.FileName);
            if(fileInfo == null) {
                fileInfo = new BunnyFileInfo() {
                    Media = mediaDescriptor,
                    LastDownloadTime = null,
                    LastLocalPath = string.Empty,
                };

                _Config.AddFile(fileInfo);
                _Config.Save();
            }

            return fileInfo;
        }

        private async Task SortMediaAsync() {
            await _Dispatcher.InvokeAsync(() => Media = new(((List<BunnyDisplayContent>)[.. Media]).Order(BunnyDisplayContentComparer.Instance).Reverse()), DispatcherPriority.Send);
        }

        private async Task SortOperationsAsync() {
            await _Dispatcher.InvokeAsync(() => Operations = new(((List<BunnyAsyncOperation>)[.. Operations]).Order(BunnyAsyncOperationComparer.Instance).Reverse()), DispatcherPriority.Send);
        }

        private async Task AddMediaToCollectionAsync(BunnyDisplayContent displayContent) {
            await _Dispatcher.InvokeAsync(() => {
                Media = new(((List<BunnyDisplayContent>)[.. Media, displayContent]).Order(BunnyDisplayContentComparer.Instance).Reverse());
            }, DispatcherPriority.Send);
        }

        private async Task AddOperationToCollectionAsync(BunnyAsyncOperation operation) {
            await _Dispatcher.InvokeAsync(() => {
                Operations = new(((List<BunnyAsyncOperation>)[.. Operations, operation]).Order(BunnyAsyncOperationComparer.Instance).Reverse());
            }, DispatcherPriority.Send);
        }

        public async Task<bool> TryLoadAsync() {
            if(!_Connector.IsConnected) {
                throw new InvalidOperationException("Connector is not connected");
            }

            await _Dispatcher.InvokeAsync(Media.Clear, DispatcherPriority.Send);

            BunnyResult<MediaDescriptor[]> mediaResult = await _Connector.GetMediaAsync().ConfigureAwait(false);
            if(!mediaResult.Success || mediaResult.Result == null) {
                return false;
            }

            List<BunnyDisplayContent> displayContents = [];
            foreach(MediaDescriptor mediaDescriptor in mediaResult.Result) {
                BunnyFileInfo fileInfo = GetOrCreateFileInfo(mediaDescriptor);
                BunnyDisplayContent displayContent = new(mediaDescriptor, fileInfo);

                fileInfo.Media = mediaDescriptor;
                displayContents.Add(displayContent);
            }

            foreach(BunnyFileInfo file in _Config.Files.ToList()) {
                if(!mediaResult.Result.Any(x => x.FileName == file.Media.FileName)) {
                    _Config.DeleteFile(file.Media.FileName); // Delete dead entries
                }
            }

            _Config.Save(); // Refresh config media

            displayContents.Sort(BunnyDisplayContentComparer.Instance);
            displayContents.Reverse();

            await _Dispatcher.InvokeAsync(() => Media = new(displayContents), DispatcherPriority.Send);

            return true;
        }

        [RelayCommand]
        protected async Task ReloadMediaAsync() {
            Mouse.OverrideCursor = Cursors.Wait;
            try {
                if(!await TryLoadAsync()) {
                    BunnyMessageBox.ShowDialog(
                        "Error",
                        "Unable to refresh / update media list",
                        BunnyButtons.Ok);
                }
            } finally {
                Mouse.OverrideCursor = null;
            }
        }

        [RelayCommand]
        protected async Task DownloadMediaAsync(MediaDescriptor mediaDescriptor) {
            SaveFileDialog dialog = new() {
                FileName = mediaDescriptor.FileName,
                DefaultExt = Path.GetExtension(mediaDescriptor.FileName)
            };

            if(!string.IsNullOrWhiteSpace(_Config.LastDownloadPath) && Directory.Exists(_Config.LastDownloadPath)) {
                dialog.DefaultDirectory = _Config.LastDownloadPath;
            }

            if(dialog.ShowDialog() != true) {
                return;
            }

            string? directoryPath = Path.GetDirectoryName(dialog.FileName);
            if(!string.IsNullOrWhiteSpace(directoryPath) && Directory.Exists(directoryPath)) {
                _Config.LastDownloadPath = directoryPath;
                _Config.Save();
            }

            if(File.Exists(dialog.FileName)) {
                File.Delete(dialog.FileName);
            }

            BunnyAsyncOperation operation = _Connector.CreateDownloadMediaOperation(mediaDescriptor, dialog.FileName);
            operation.StatusChanged += OnStatusChanged;

            await _Dispatcher.InvokeAsync(() => Operations.Insert(0, operation), DispatcherPriority.Send);

            operation.Start();

            await SortOperationsAsync();
        }

        private async void OnStatusChanged(BunnyAsyncOperation operation, BunnyStatusType statusType) {
            if(statusType == BunnyStatusType.Completed || statusType == BunnyStatusType.Cancelled || statusType == BunnyStatusType.Failed) {
                operation.StatusChanged -= OnStatusChanged;

                if(statusType == BunnyStatusType.Completed && operation.Context is UploadContext uploadContext) {
                    BunnyFileInfo fileInfo = new() {
                        Media = uploadContext.UploadFile,
                        LastLocalPath = uploadContext.LocalFile.FullName,
                        LastDownloadTime = null
                    };

                    _Config.AddOrOverwriteFile(fileInfo);
                    _Config.Save();

                    BunnyDisplayContent displayContent = new(uploadContext.UploadFile, fileInfo);

                    await AddMediaToCollectionAsync(displayContent);
                }

                if(statusType == BunnyStatusType.Completed && operation.Context is DownloadContext downloadContext) {
                    BunnyFileInfo? fileInfo = _Config.GetFile(downloadContext.DownloadFile.FileName);
                    if(fileInfo == null) {
                        fileInfo = new() {
                            Media = downloadContext.DownloadFile,
                            LastLocalPath = downloadContext.LocalFile.FullName,
                            LastDownloadTime = DateTime.Now,
                        };

                        _Config.AddOrOverwriteFile(fileInfo);
                    } else {
                        fileInfo.Media.UploadTime = downloadContext.DownloadFile.UploadTime; // In case of outdated data
                        fileInfo.Media.FileSize = downloadContext.DownloadFile.FileSize;

                        fileInfo.LastDownloadTime = DateTime.Now;
                        fileInfo.LastLocalPath = downloadContext.LocalFile.FullName;
                    }

                    _Config.Save();

                    await _Dispatcher.InvokeAsync(() => Media.FirstOrDefault(x => x.Media.FileName == downloadContext.DownloadFile.FileName)?.Refresh(), DispatcherPriority.Send);
                }

                await SortMediaAsync();
                await SortOperationsAsync();
            }
        }

        [RelayCommand]
        protected async Task DeleteMediaAsync(BunnyDisplayContent displayContent) {
            if(!displayContent.FileInfo.ExistsLocally) {
                await DeleteRemoteMediaAsync(displayContent.Media);
                return;
            }

            BunnyButton localButton = new("Locally");
            BunnyButton remoteButton = new("Remotely");

            var messageResult = BunnyMessageBox.ShowDialog(
               "Delete file",
               "Do you want to delete the file locally or remotely?",
               [localButton, remoteButton, BunnyButton.Cancel]);


            if(messageResult == BunnyButton.Cancel) {
                return;
            }

            if(messageResult == localButton) {
                await DeleteLocalMediaAsync(displayContent);
            } else if(messageResult == remoteButton) {
                await DeleteRemoteMediaAsync(displayContent.Media);
            }
        }

        [RelayCommand]
        protected async Task DeleteRemoteMediaAsync(MediaDescriptor mediaDescriptor) {
            if(BunnyMessageBox.ShowDialog(
                "Deleting file",
                $"Are you sure you want to permanently delete '{mediaDescriptor.FileName}' remotely?",
                BunnyButtons.YesNo) != BunnyButton.Yes) {
                return;
            }

            if((await _Connector.DeleteMediaAsync(mediaDescriptor.FileName)).Success) {
                await _Dispatcher.InvokeAsync(() => {
                    BunnyDisplayContent? displayContent = Media.FirstOrDefault(x => x.Media.FileName == mediaDescriptor.FileName);
                    if(displayContent != null) {
                        Media.Remove(displayContent);
                    }
                }, DispatcherPriority.Send);
                _Config.DeleteFile(mediaDescriptor.FileName);
                _Config.Save();
            } else {
                BunnyMessageBox.ShowDialog("Error", "An error occurred while trying to delete the file.", BunnyButtons.Ok);
            }
        }

        [RelayCommand]
        protected async Task DeleteLocalMediaAsync(BunnyDisplayContent displayContent) {
            if(BunnyMessageBox.ShowDialog(
                "Deleting file",
                $"Are you sure you want to delete '{displayContent.Media.FileName}' locally?",
                BunnyButtons.YesNo) != BunnyButton.Yes) {
                return;
            }

            if(displayContent.FileInfo.ExistsLocally) {
                displayContent.FileInfo.LocalFile?.Delete();
                displayContent.Refresh();
            }

            await SortMediaAsync();
        }

        [RelayCommand]
        protected async Task RefreshMediaAsync(BunnyDisplayContent displayContent) {
            displayContent.Refresh();
            await SortMediaAsync();
        }

        [RelayCommand]
        protected async Task UploadMediaAsync() {
            OpenFileDialog dialog = new() {
                Multiselect = true,
            };

            if(!string.IsNullOrWhiteSpace(_Config.LastUploadPath) && Directory.Exists(_Config.LastUploadPath)) {
                dialog.DefaultDirectory = _Config.LastUploadPath;
            }

            if(dialog.ShowDialog() != true || dialog.FileNames.Length == 0) {
                return;
            }

            string? directoryPath = Path.GetDirectoryName(dialog.FileNames[0]);
            if(!string.IsNullOrWhiteSpace(directoryPath)) {
                _Config.LastUploadPath = directoryPath;
                _Config.Save();
            }

            foreach(string fileName in dialog.FileNames) {
                FileInfo fInfo = new(fileName);

                BunnyDisplayContent? displayContent = Media.FirstOrDefault(x => x.Media.FileName == fInfo.Name);
                if(displayContent != null) {
                    BunnyMessageBox.ShowDialog(
                        "Upload file",
                        $"Cannot upload '{fInfo.Name}' because a media of the same name is already uploaded",
                        BunnyButtons.Ok);
                    continue;
                }

                await UploadMediaAsyncInternal(fInfo);
                await Task.Delay(200); // Give some processing time
            }
        }

        protected async Task UploadMediaAsyncInternal(FileInfo fInfo) {
            BunnyAsyncOperation operation = _Connector.CreateUploadMediaOperation(fInfo);
            operation.StatusChanged += OnStatusChanged;

            await _Dispatcher.InvokeAsync(() => Operations.Insert(0, operation), DispatcherPriority.Send);

            operation.Start();

            await SortOperationsAsync();
        }

        [RelayCommand]
        protected async Task DropUploadMediaAsync(DragEventArgs e) {
            if(null != e.Data && e.Data.GetDataPresent(DataFormats.FileDrop)) {
                e.Handled = true;

                if(e.Data.GetData(DataFormats.FileDrop) is string[] data) {
                    if(BunnyMessageBox.ShowDialog(
                        "Upload file(s)",
                        $"Are you sure you want to upload {data.Length} file(s)?",
                        BunnyButtons.YesNo) != BunnyButton.Yes) {
                        return;
                    }

                    foreach(string fileName in data) {
                        FileInfo fInfo = new(fileName);
                        if(!fInfo.Exists) {
                            continue;
                        }

                        BunnyDisplayContent? displayContent = Media.FirstOrDefault(x => x.Media.FileName == fInfo.Name);
                        if(displayContent != null) {
                            BunnyMessageBox.ShowDialog(
                                "Upload file",
                                $"Cannot upload '{fInfo.Name}' because a media of the same name is already uploaded",
                                BunnyButtons.Ok);
                            continue;
                        }

                        await UploadMediaAsyncInternal(fInfo);
                        await Task.Delay(200); // Give some processing time
                    }
                }
            }
        }

        [RelayCommand]
        protected static void CancelOperation(BunnyAsyncOperation operation) {
            if(!operation.IsOngoing) {
                BunnyMessageBox.ShowDialog(
                    "Cancel ongoing operation",
                    "The selected operation has already ended and cannot be cancelled.",
                    BunnyButtons.Ok);
                return;
            }

            operation.TrySetCancelled();
        }

        [RelayCommand]
        protected async Task DeleteOperationAsync(BunnyAsyncOperation operation) {
            if(operation.IsOngoing) {
                if(BunnyMessageBox.ShowDialog(
                    "Delete ongoing operation",
                    "Are you sure you want to delete and cancel the ongoing operation?",
                    BunnyButtons.YesNo) != BunnyButton.Yes) {
                    return;
                }

                operation.TrySetCancelled();
            }

            await _Dispatcher.InvokeAsync(() => Operations.Remove(operation), DispatcherPriority.Send);
        }

        [RelayCommand]
        protected static void OpenLocalFileFromDisplayContent(BunnyDisplayContent displayContent) {
            if(displayContent.FileInfo.ExistsLocally) {
                string? directoryPath = Path.GetDirectoryName(displayContent.FileInfo.LocalFile?.FullName ?? string.Empty);

                if(string.IsNullOrWhiteSpace(directoryPath)) {
                    return;
                }

                Process.Start("explorer.exe", directoryPath);
            }
        }

        [RelayCommand]
        protected static void OpenLocalFile(BunnyAsyncOperation operation) {
            string? directoryPath = string.Empty;

            if(operation.Context is UploadContext uploadContext) {
                directoryPath = Path.GetDirectoryName(uploadContext.LocalFile.FullName);
            }

            if(operation.Context is DownloadContext downloadContext) {
                directoryPath = Path.GetDirectoryName(downloadContext.LocalFile.FullName);
            }

            if(string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath)) {
                return;
            }

            Process.Start("explorer.exe", directoryPath);
        }

        [RelayCommand]
        protected async Task RenameMediaAsync(BunnyDisplayContent content) {
            if(BunnyRenameBox.ShowDialog(content.Media.FileName, out string newMediaName)) {
                BunnyResult<MediaDescriptor> renameResult = await _Connector.RenameMediaAsync(content.Media.FileName, newMediaName);

                if(renameResult.Success && renameResult.Result != null) {
                    BunnyFileInfo fileInfo = _Config.GetFile(content.Media.FileName)!;
                    renameResult.Result.CopyTo(content.Media).CopyTo(fileInfo.Media);

                    _Config.AddOrOverwriteFile(fileInfo);
                    _Config.Save();

                    await RefreshMediaAsync(content);
                } else {
                    renameResult.ShowResultMessage(message: "Unable to rename file", fallbackReason: "An unknown error occurred", dispatcher: _Dispatcher);
                }
            }
        }

        [RelayCommand]
        protected async Task CopyPublicLinkAsync(BunnyDisplayContent content) {
            if(!content.Media.IsPublished) {
                return;
            }

            if(string.IsNullOrWhiteSpace(content.Media.PublicAccessId)) {
                BunnyMessageBox.ShowDialog(
                    "Error", 
                    $"Missing public access id for file '{content.Media.FileName}'", 
                    BunnyButtons.Ok);
                return;
            }

            if(content.Media.PublicAccessEndTime.HasValue && content.Media.PublicAccessEndTime.Value < DateTime.Now) {
                BunnyMessageBox.ShowDialog(
                    "Link expired", 
                    $"The public link for the file '{content.Media.FileName}' expired on {content.Media.PublicAccessEndTime.Value:g}", 
                    BunnyButtons.Ok);
                content.Media.SetStateToUnpublished();
                
                await RefreshMediaAsync(content);
                return;
            }

            try {
                if(content.Media.IsPasswordProtected) {
                    Clipboard.SetText($"{Constants.BaseUrl}file/protected/access?id={content.Media.PublicAccessId}", TextDataFormat.UnicodeText);
                } else {
                    Clipboard.SetText($"{Constants.BaseUrl}file?id={content.Media.PublicAccessId}", TextDataFormat.UnicodeText);
                }
            } catch(Exception) {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: "Unable to copy link to clipboard.",
                    buttons: BunnyButtons.Ok);
            }
        }

        [RelayCommand]
        protected async Task EditPublishMediaAsync(BunnyDisplayContent displayContent) {
            BunnyPublishBox publishDialogue = new(_Connector, displayContent);
            publishDialogue.ShowDialog();

            if(publishDialogue.MediaUpdated && publishDialogue.UpdatedMedia != null) {
                BunnyFileInfo fileInfo = _Config.GetFile(displayContent.Media.FileName)!;
                publishDialogue.UpdatedMedia.CopyTo(displayContent.Media).CopyTo(fileInfo.Media);

                _Config.AddOrOverwriteFile(fileInfo);
                _Config.Save();

                await RefreshMediaAsync(displayContent);
            }
        }

        [RelayCommand]
        protected async Task UnpublishMediaAsync(BunnyDisplayContent displayContent) {
            if(BunnyMessageBox.ShowDialog(
                    "Unpublish media",
                    "Are you sure you want to unpublish this media?",
                    BunnyButtons.YesNo) != BunnyButton.Yes) {
                return;
            }

            BunnyResult<MediaDescriptor> unpublishResult = await _Connector.UnpublishMediaAsync(displayContent.Media.FileName);
            if(unpublishResult.Success && unpublishResult.Result != null) {
                BunnyFileInfo fileInfo = _Config.GetFile(displayContent.Media.FileName)!;
                unpublishResult.Result.CopyTo(displayContent.Media).CopyTo(fileInfo.Media);

                _Config.AddOrOverwriteFile(fileInfo);
                _Config.Save();

                await RefreshMediaAsync(displayContent);
            } else {
                BunnyMessageBox.ShowDialog(
                    "Error",
                    "The file could not be unpublished.",
                    BunnyButtons.Ok);
            }
        }

        [RelayCommand]
        protected void OpenFileInfo(MediaDescriptor mediaDescriptor) {
            BunnyFileInfo fileInfo = GetOrCreateFileInfo(mediaDescriptor);
            BunnyFileInfoBox infoDialog = new(fileInfo);

            infoDialog.ShowDialog();
        }
    }
}