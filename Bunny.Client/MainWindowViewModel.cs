using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.ViewModels;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace Bunny {
    public partial class MainWindowViewModel : ObservableObject {
        [ObservableProperty]
        protected FrameworkElement _ViewComponent = new LoadingView();

        [ObservableProperty]
        protected bool _IsConnected;

        protected BunnyConnector _Connector;
        protected Dispatcher _Dispatcher;

        public MainWindowViewModel(Dispatcher dispatcher) {
            _Connector = new();
            _Dispatcher = dispatcher;

            _Dispatcher.InvokeAsync(InitializeAsync, DispatcherPriority.Send);
        }

        protected async Task InitializeAsync() {
            try {
                // await Task.Delay(TimeSpan.FromSeconds(2)); // bunny loading appreciation

#if DEBUG
                BunnyMessageBox.ShowDialog(
                    title: "Ready to connect?",
                    description: "Waiting for developer input to attempt server connection.",
                    buttons: BunnyButtons.Ok);
#endif

                BunnyConfig config = BunnyConfig.Load();
                if(string.IsNullOrWhiteSpace(config.LicenseToken)) {
                    RegisterView view = new();
                    RegisterViewModel viewModel = new(_Connector);

                    view.DataContext = viewModel;
                    viewModel.Registered += OnUserRegistered;

                    await _Dispatcher.InvokeAsync(() => ViewComponent = view);
                } else {
                    BunnyResult loginResult = await _Connector.LoginAsync(config.LicenseToken, config.CredentialsEmail, config.CredentialsToken);
                    if(!loginResult.Success) {
                        await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView("Unable to login, license expired or invalid user id"));
                        
                        config.LicenseToken = string.Empty;
                        config.Save();
                        
                        return;
                    }

                    await LoadMediaAsync();
                }
            } catch(Exception ex) {
#if DEBUG
                Debug.WriteLine(ex);
                _ = Task.Run(InitializeAsync);
#else
                await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView($"An internal error occurred\n{ex.GetType().Name}: {ex.Message}"));
#endif
            }
        }

        private async void OnUserRegistered(object? sender, EventArgs e) {
            if(sender is RegisterViewModel viewModel) {
                BunnyConfig config = BunnyConfig.Load();

                config.LicenseToken = viewModel.LicenseKey;
                config.CredentialsEmail = viewModel.Email;
                config.CredentialsToken = viewModel.Password.ToSHA256Hash();
                config.Save();
                
                await LoadMediaAsync();
            }
        }

        protected async Task LoadMediaAsync() {
            BunnyResult connectResult = await _Connector.ConnectAsync();
            await _Dispatcher.InvokeAsync(() => IsConnected = connectResult.Success);

            if(connectResult.Success) {
                MediaView view = new();
                MediaViewModel viewModel = new(view.Dispatcher, _Connector);

                view.DataContext = viewModel;

                if(!await viewModel.TryLoadAsync()) {
                    await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView("An internal server error occurred"));
                    return;
                }

                await _Dispatcher.InvokeAsync(() => ViewComponent = view);
            } else {
                await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView("Unable to connect to server"));
            }
        }

    }
}