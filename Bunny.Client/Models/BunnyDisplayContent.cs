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

            var sorted = (List<string>)[x.Media.Name, y.Media.Name];
            sorted.Sort();

            return sorted[0] == x.Media.Name ? 1 : -1;
        }
    }

    public partial class BunnyDisplayContent(MediaInfo media, BunnyFileInfo fileInfo) : ObservableObject {
        public MediaInfo Media { get; } = media;
        public BunnyFileInfo FileInfo { get; } = fileInfo;

        public void Refresh() {
            FileInfo.Refresh();

            OnPropertyChanged(nameof(Media));
            OnPropertyChanged(nameof(FileInfo));
        }
    }
}