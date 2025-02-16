using Bunny.Shared.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bunny.Models {
    public class BunnyDisplayContentComparer : IComparer<BunnyDisplayContent> {
        public static readonly BunnyDisplayContentComparer Instance = new();

        public int Compare(BunnyDisplayContent? x, BunnyDisplayContent? y) {
            if(x == null) {
                if(y == null) {
                    return 0;
                }

                return -1;
            } else if(y == null) {
                return 1;
            }

            if(x.FileInfo.ExistsLocally && !y.FileInfo.ExistsLocally) {
                return 1;
            } else if(!x.FileInfo.ExistsLocally && y.FileInfo.ExistsLocally) {
                return -1;
            }

            var sorted = (List<string>)[x.Media.FileName, y.Media.FileName];
            sorted.Sort();

            return sorted[0] == x.Media.FileName ? 1 : -1;
        }
    }

    public partial class BunnyDisplayContent(MediaDescriptor media, BunnyFileInfo fileInfo) : ObservableObject {
        public MediaDescriptor Media { get; } = media;
        public BunnyFileInfo FileInfo { get; } = fileInfo;

        public void Refresh() {
            FileInfo.Refresh();

            OnPropertyChanged(nameof(Media));
            OnPropertyChanged(nameof(FileInfo));
        }
    }
}