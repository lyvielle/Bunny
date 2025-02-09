using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    public partial class MediaView : UserControl {

        protected readonly Brush _UploadDashedBorderBrush = new SolidColorBrush(Color.FromRgb(0xC6, 0xC6, 0xC6));
        //protected readonly Brush _UploadDashedBorderSelectedBrush = Brushes.Pink;
        protected readonly Brush _UploadDashedBorderSelectedBrush = new SolidColorBrush(Color.FromRgb(0x86, 0x86, 0x86));

        protected readonly Brush _UploadDashedBorderBackgroundBrush = Brushes.White;
        protected readonly Brush _UploadDashedBorderBackgroundSelectedBrush = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA));

        protected readonly Brush _UploadTextBrush = new SolidColorBrush(Color.FromRgb(0xC6, 0xC6, 0xC6));
        protected readonly Brush _UploadTextSelectedBrush = new SolidColorBrush(Color.FromRgb(0x86, 0x86, 0x86));

        protected readonly Brush _UploadCloudBrush = new SolidColorBrush(Color.FromRgb(0xC6, 0xC6, 0xC6));
        protected readonly Brush _UploadCloudSelectedBrush = new SolidColorBrush(Color.FromRgb(0xF6, 0xC8, 0xD2));

        public MediaView() {
            InitializeComponent();
        }

        protected readonly object _Lock = new();
        private void HighlightUploadArea() {
            lock(_Lock) {
                uploadDashedBorder.DashedBorderBrush = _UploadDashedBorderSelectedBrush;
                uploadDashedBorder.Background = _UploadDashedBorderBackgroundSelectedBrush;
                uploadText.Foreground = _UploadTextSelectedBrush;
                uploadCloudLeft.Foreground = _UploadCloudSelectedBrush;
                uploadCloudRight.Foreground = _UploadCloudSelectedBrush;
            }
        }

        private void UnhighlightUploadArea() {
            lock(_Lock) {
                uploadDashedBorder.DashedBorderBrush = _UploadDashedBorderBrush;
                uploadDashedBorder.Background = _UploadDashedBorderBackgroundBrush;
                uploadText.Foreground = _UploadTextBrush;
                uploadCloudLeft.Foreground = _UploadCloudBrush;
                uploadCloudRight.Foreground = _UploadCloudBrush;
            }
        }

        private void OnUploadMouseEnter(object sender, MouseEventArgs e) => HighlightUploadArea();
        private void OnUploadMouseLeave(object sender, MouseEventArgs e) => UnhighlightUploadArea();

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e) {
            if(string.IsNullOrWhiteSpace(((Wpf.Ui.Controls.TextBox)e.Source).Text)) {
                searchTextIcon.Visibility = Visibility.Visible;
            } else {
                searchTextIcon.Visibility = Visibility.Collapsed;
            }
        }

        private void OnUploadPreviewDragOver(object sender, DragEventArgs e) {
            if(e.Data.GetDataPresent(DataFormats.FileDrop)) {
                e.Effects = DragDropEffects.Copy;
                e.Handled = true;
            } else {
                e.Effects = DragDropEffects.None;
            }
        }

        private void OnUploadPreviewDragEnter(object sender, DragEventArgs e) => HighlightUploadArea();
        private void OnUploadPreviewDragLeave(object sender, DragEventArgs e) => UnhighlightUploadArea();

        private async void OnCopyLinkMouseUp(object sender, MouseButtonEventArgs e) {
            ImageIcon icon = (ImageIcon)sender;
            ToolTip toolTip = new() {
                Content = "Copied link"
            };

            icon.ToolTip = toolTip;
            toolTip.IsOpen = true;

            await Task.Delay(500);

            toolTip.IsOpen = false;
        }
    }
}