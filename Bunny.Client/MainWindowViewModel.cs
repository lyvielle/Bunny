using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.ViewModels;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace Bunny {
    public partial class MainWindowViewModel : ObservableObject, IDisposable {
        [ObservableProperty]
        protected FrameworkElement _ViewComponent = new LoadingView();

        [ObservableProperty]
        protected bool _IsConnected;

        protected BunnyConnector _Connector;
        protected Dispatcher _Dispatcher;

        protected RegisterView? _RegisterViewComponent = null;
        protected RegisterViewModel? _RegisterViewModelComponent = null;

        public RegisterView RegisterViewComponent {
            get {
                if(_RegisterViewComponent == null) {
                    _RegisterViewModelComponent = new(_Connector);
                    _RegisterViewModelComponent.OnRegistered += OnUserRegistered;
                    _RegisterViewModelComponent.OnNavigateToLogin += (_, _) => _ = NavigateToAsync(nameof(LoginView));

                    _RegisterViewComponent = new() { DataContext = _RegisterViewModelComponent };
                }

                return _RegisterViewComponent;
            }
        }

        protected LoginView? _LoginViewComponent = null;
        protected LoginViewModel? _LoginViewModelComponent = null;

        public LoginView LoginViewComponent {
            get {
                if(_LoginViewComponent == null) {
                    BunnyConfig bunnyConfig = BunnyConfig.Load();

                    _LoginViewModelComponent = new(_Connector, bunnyConfig.LicenseToken, bunnyConfig.CredentialsEmail);
                    _LoginViewModelComponent.OnLogin += OnUserLogin;
                    _LoginViewModelComponent.OnNavigateToRegister += (_, _) => _ = NavigateToAsync(nameof(RegisterView));

                    _LoginViewComponent = new() { DataContext = _LoginViewModelComponent };
                }

                return _LoginViewComponent;
            }
        }

        public MainWindowViewModel(Dispatcher dispatcher) {
            _Connector = new();
            _Dispatcher = dispatcher;

            Task.Run(InitializeAsync);
        }

        protected async Task InitializeAsync() {
            try {
#if DEBUG
                await _Dispatcher.InvokeAsync(() => {
                    BunnyMessageBox.ShowDialog(
                        title: "Ready to connect?",
                        description: "Waiting for developer input to attempt server connection.",
                        buttons: BunnyButtons.Ok);
                });
#endif

                BunnyConfig config = BunnyConfig.Load();
                if(string.IsNullOrWhiteSpace(config.LicenseToken)) {
                    await NavigateToAsync(nameof(RegisterView));
                } else {
                    BunnyResult loginResult = await _Connector.LoginAsync(config.LicenseToken, config.CredentialsEmail, config.CredentialsToken);
                    if(!loginResult.Success) {
                        await _Dispatcher.InvokeAsync(() => {
                            BunnyMessageBox.ShowDialog(
                                title: "Error",
                                description: "Unable to automatically login. " + (loginResult.HasFailReason ? loginResult.FailReason + "." : "An unknown error occurred."),
                                buttons: BunnyButtons.Ok);
                        });

                        await NavigateToAsync(nameof(LoginView));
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

        private async Task NavigateToAsync(string componentName) {
            await _Dispatcher.InvokeAsync(() => {
                FrameworkElement? component = componentName switch {
                    nameof(RegisterView) => RegisterViewComponent,
                    nameof(LoginView) => LoginViewComponent,
                    _ => null
                };

                ViewComponent = component ?? new ErrorView("An unknown error occurred");
            });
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

        private async void OnUserLogin(object? sender, EventArgs e) {
            if(sender is LoginViewModel viewModel) {
                BunnyConfig config = BunnyConfig.Load();

                config.LicenseToken = viewModel.LicenseKey;
                config.CredentialsEmail = viewModel.Email;
                config.CredentialsToken = viewModel.Password.ToSHA256Hash();
                config.Save();

                await LoadMediaAsync();
            }
        }

        protected async Task LoadMediaAsync() {
            try {
                BunnyResult connectResult = await _Connector.ConnectAsync();
                await _Dispatcher.InvokeAsync(() => IsConnected = connectResult.Success);

                if(connectResult.Success) {
                    await _Dispatcher.InvokeAsync(async () => {
                        MediaView view = new();
                        MediaViewModel viewModel = new(view.Dispatcher, _Connector);

                        view.DataContext = viewModel;

                        if(!await viewModel.TryLoadAsync()) {
                            ViewComponent = new ErrorView("An internal server error occurred");
                            return;
                        }

                        ViewComponent = view;
                    });
                } else {
                    await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView("Unable to connect to server"));
                }
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                await _Dispatcher.InvokeAsync(() => ViewComponent = new ErrorView("An unknown error occurred"));
            }
        }

        public void Dispose() {
            _Connector.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}