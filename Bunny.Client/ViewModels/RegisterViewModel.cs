using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Configuration;

namespace Bunny.ViewModels {
    public partial class RegisterViewModel : ObservableValidator {

        public event EventHandler? OnRegistered;
        public event EventHandler? OnNavigateToLogin;

        [StringLength(maximumLength: 64, ErrorMessage = "Invalid license key format", MinimumLength = 64)]
        public string LicenseKey {
            get => _LicenseKey;
            set {
                SetProperty(ref _LicenseKey, value, validate: true);
                OnPropertyChanged(nameof(CanRegister));
            }
        }

        protected string _LicenseKey = string.Empty;

        [StringLength(maximumLength: 15, ErrorMessage = "Username must be between 3 and 15 characters long", MinimumLength = 3)]
        public string Username {
            get => _Username;
            set {
                SetProperty(ref _Username, value, validate: true);
                OnPropertyChanged(nameof(CanRegister));
            }
        }

        protected string _Username = string.Empty;

        [RegexStringValidator(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$")]
        [MinLength(3, ErrorMessage = "E-Mail address too short")]
        public string Email {
            get => _Email;
            set {
                SetProperty(ref _Email, value, validate: true);
                OnPropertyChanged(nameof(CanRegister));
            }
        }

        protected string _Email = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Password))]
        [NotifyPropertyChangedFor(nameof(CanRegister))]
        protected string _PasswordText = string.Empty;

        [RegexStringValidator(@"^(?=.*?[A-Z])(?=.*?[a-z])(?=.*?[0-9]).{5,}$")]
        [StringLength(maximumLength: 30, ErrorMessage = "Password must be betweeen 5 and 15 characters long", MinimumLength = 5)]
        public string Password {
            get => _Password;
            set {
                SetProperty(ref _Password, value, validate: true);
                OnPropertyChanged(nameof(CanRegister));
            }
        }

        protected string _Password = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotReadOnly))]
        [NotifyPropertyChangedFor(nameof(CanRegister))]
        protected bool _IsReadOnly = false;

        public bool IsNotReadOnly {
            get { return !IsReadOnly; }
        }

        public bool CanRegister {
            get {
                return !IsReadOnly && !HasErrors
                    && !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(PasswordText) && !string.IsNullOrWhiteSpace(LicenseKey); ;
            }
        }

        public BunnyConnector Connector { get; }

        public RegisterViewModel(BunnyConnector connector) {
            Connector = connector;
            ErrorsChanged += OnErrorsChanged;
        }

        private void OnErrorsChanged(object? sender, DataErrorsChangedEventArgs e) {
            OnPropertyChanged(nameof(CanRegister));
        }

        [RelayCommand]
        protected async Task RegisterAsync() {
            if(HasErrors) {
                return;
            }

            IsReadOnly = true;

            BunnyResult registerResult = await Connector.RegisterAsync(LicenseKey, Username, Email, Password.ToSHA256Hash());
            if(registerResult.Success) {
                BunnyMessageBox.ShowDialog(
                    title: "Success",
                    description: "License key accepted",
                    buttons: BunnyButtons.Ok);

                OnRegistered?.Invoke(this, EventArgs.Empty);
            } else {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: "Unable to create account. " + (registerResult.HasFailReason ? registerResult.FailReason + "." : "An unknown error ocurred."),
                    buttons: BunnyButtons.Ok);

                IsReadOnly = false;
            }
        }

        [RelayCommand]
        protected void NavigateToLogin() {
            OnNavigateToLogin?.Invoke(this, EventArgs.Empty);
        }

    }
}