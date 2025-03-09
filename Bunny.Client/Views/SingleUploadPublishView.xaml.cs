using Bunny.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Bunny.Views {
    [ObservableObject]
    public partial class SingleUploadPublishView : UserControl {
        public SingleUploadPublishViewModel? ViewModel {
            get {
                return DataContext as SingleUploadPublishViewModel;
            }
        }
        
        public SingleUploadPublishView() {
            InitializeComponent();
        }

        public void SetViewModel(SingleUploadPublishViewModel viewModel) {
            DataContext = viewModel;
        }

        private void OnClearEndDateClicked(object sender, RoutedEventArgs e) {
            if(ViewModel != null) {
                ViewModel.SelectedDate = null;
            }
        }

        private async void OnCopyToClipboardClicked(object sender, RoutedEventArgs e) {
            if(sender is FrameworkElement frameworkElement) {
                ToolTip toolTip = new() {
                    Content = "Copied link"
                };

                frameworkElement.ToolTip = toolTip;
                toolTip.IsOpen = true;

                await Task.Delay(500);

                toolTip.IsOpen = false;
            }
        }

        private void OnPasswordCheckBoxChecked(object sender, RoutedEventArgs e) {
            if(ViewModel != null) {
                if(BunnyPasswordInputBox.ShowDialog(out string passwordText)) {
                    ViewModel.Password = passwordText;
                    ViewModel.UsePassword = true;
                } else {
                    ((CheckBox)sender).IsChecked = false;
                }
            }
        }

        private void OnPasswordCheckBoxUnchecked(object sender, RoutedEventArgs e) {
            if(ViewModel != null) {
                ViewModel.Password = string.Empty;
                ViewModel.UsePassword = false;
            }
        }
    }
}