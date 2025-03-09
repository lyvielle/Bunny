using Bunny.Models;
using Bunny.Shared.Models;
using Bunny.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    [ObservableObject]
    public partial class SingleUploadView : FluentWindow {

        [ObservableProperty]
        protected FrameworkElement? _ViewComponent = null;
        public SingleUploadViewModel? ViewModel { get; protected set; } = null;


        public void SetViewModel(SingleUploadViewModel viewModel) {
            ViewModel = viewModel;
            DataContext = viewModel;

            viewModel.OnSuccess += OnUploadSuccess;
            viewModel.OnFail += OnUploadFail;

            SingleUploadProgressView progressView = new();
            ViewComponent = progressView;

            if(!IsInitialized) {
                InitializeComponent();
            }

            progressView.SetViewModel(viewModel);
        }

        private void OnUploadFail(object sender, BunnyAsyncOperation<UploadContext>? uploadContext) => Close();
        private void OnUploadSuccess(object sender, BunnyAsyncOperation<UploadContext> uploadContext, MediaDescriptor mediaDescriptor, BunnyConnector connector) {
            if(ViewModel == null) {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: $"Missing {nameof(SingleUploadViewModel)}",
                    buttons: BunnyButtons.Ok);
                return;
            }

            SingleUploadPublishView publishView = new();
            SingleUploadPublishViewModel publishViewModel = new(connector, uploadContext, mediaDescriptor, publishView.Dispatcher);

            publishViewModel.OnFinish += OnPublishViewFinished;
            publishView.DataContext = publishViewModel;


            Width = publishView.MaxWidth;
            Height = publishView.MaxHeight;

            ViewComponent = publishView;
        }

        private void OnPublishViewFinished(object sender, MediaDescriptor mediaDescriptor) {
            Close();
        }
    }
}