using Bunny.ViewModels;
using LiveChartsCore.Kernel.Sketches;
using System.Windows.Controls;

namespace Bunny.Views {
    public partial class SingleUploadProgressView : UserControl {
        public SingleUploadViewModel? ViewModel { get; protected set; } = null;
        
        public SingleUploadProgressView() {
            InitializeComponent();
        }

        public void SetViewModel(SingleUploadViewModel viewModel) {
            ViewModel = viewModel;
            DataContext = viewModel;

            ViewModel.OnStartFillingChartData += OnStartFillingChartData;
        }

        private async void OnStartFillingChartData(object sender, Models.BunnyAsyncOperation<Models.UploadContext> uploadContext) {
            await Dispatcher.InvokeAsync(async () => {
                await Task.Delay(250);
                ICartesianAxis xAxis = chart.XAxes.First();
                ICartesianAxis yAxis = chart.YAxes.First();

                xAxis.LabelsAlignment = LiveChartsCore.Drawing.Align.Middle;
                yAxis.LabelsAlignment = LiveChartsCore.Drawing.Align.Middle;

            }, System.Windows.Threading.DispatcherPriority.Render);
        }
    }
}