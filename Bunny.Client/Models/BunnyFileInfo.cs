using Bunny.Shared.Models;
using ByteSizeLib;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Bunny.Models {
    public class BunnyFileInfo : INotifyPropertyChanged {
        [JsonPropertyName("mediaDescriptor"), JsonInclude]
        public MediaDescriptor Media { get; set; } = null!;

        protected string _LastLocalPath = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        [JsonPropertyName("lastLocalPath"), JsonInclude]
        public string LastLocalPath {
            get { return _LastLocalPath; }
            set {
                _LastLocalPath = value;
                if(!string.IsNullOrWhiteSpace(LastLocalPath) && File.Exists(LastLocalPath)) {
                    LocalFile = new FileInfo(LastLocalPath);
                } else {
                    LocalFile = null;
                }

                Refresh();
            }
        }

        [JsonPropertyName("lastDownloadTime"), JsonInclude]
        public DateTime? LastDownloadTime { get; set; } = null;

        [JsonIgnore]
        public string FileExtension {
            get {
                if(Media == null) {
                    return string.Empty;
                }

                string fileExtension = Path.GetExtension(Media.FileName.ToUpper());
                if(fileExtension.StartsWith('.')) {
                    fileExtension = fileExtension[1..];
                }

                return fileExtension;
            }
        }

        [JsonIgnore]
        public string FileSizeHuman {
            get {
                if(Media == null || Media.FileSize < 0) {
                    return "0 bytes";
                }

                ByteSize byteSize = ByteSize.FromBytes(Media.FileSize);
                return $"{Math.Round(byteSize.LargestWholeNumberDecimalValue, 2)}{byteSize.LargestWholeNumberDecimalSymbol}";
            }
        }

        [JsonIgnore]
        public string FileSizeBytes {
            get {
                if(Media == null || Media.FileSize < 0) {
                    return "0 bytes";
                }

                return $"{Media.FileSize:N0} bytes";
            }
        }

        [JsonIgnore]
        public string UploadDate {
            get {
                if(Media == null) {
                    return string.Empty;
                }

                return $"{Media.UploadTime:g}";
            }
        }

        [JsonIgnore]
        public string PubliclyAvailableText {
            get {
                if(Media != null && Media.IsPublished) {
                    if(!Media.PublicAccessEndTime.HasValue) {
                        return "File is publicly available";
                    }

                    return $"File is publicly available until until the {Media.PublicAccessEndTime.Value:g}";
                }

                return "File has not been published";
            }
        }

        [JsonIgnore]
        public string DownloadDate {
            get {
                if(LastDownloadTime.HasValue && LastDownloadTime.Value != DateTime.MinValue) {
                    return $"{LastDownloadTime.Value:g}";
                } else {
                    return "/";
                }
            }
        }

        [JsonIgnore]
        public string LocalPath {
            get {
                if(!string.IsNullOrWhiteSpace(LastLocalPath) && File.Exists(LastLocalPath)) {
                    return LastLocalPath;
                } else {
                    return string.Empty;
                }
            }
        }

        [JsonIgnore]
        public bool ExistsLocally {
            get {
                if(LocalFile != null) {
                    LocalFile.Refresh();
                    if(LocalFile.Exists) {
                        return true;
                    } else {
                        LocalFile = null;
                        Refresh();

                        return false;
                    }
                }

                return false;
            }
        }

        [JsonIgnore]
        public FileInfo? LocalFile { get; private set; } = null;

        public void Refresh() {
            if(!ExistsLocally) {
                LocalFile = null;
            }

            OnPropertyChanged(nameof(ExistsLocally));
            OnPropertyChanged(nameof(LastLocalPath));
            OnPropertyChanged(nameof(Media));
            OnPropertyChanged(nameof(LastDownloadTime));
            OnPropertyChanged(nameof(FileExtension));
            OnPropertyChanged(nameof(FileSizeHuman));
            OnPropertyChanged(nameof(FileSizeBytes));
            OnPropertyChanged(nameof(UploadDate));
            OnPropertyChanged(nameof(DownloadDate));
            OnPropertyChanged(nameof(LocalPath));
            OnPropertyChanged(nameof(LocalFile));
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}