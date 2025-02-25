using Bunny.Models;
using Bunny.Shared.Extensions;
using Bunny.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.Configuration;

namespace Bunny.ViewModels {
    public partial class LoginViewModel : ObservableValidator {
        public event EventHandler? OnLogin;
        public event EventHandler? OnNavigateToRegister;

        [StringLength(maximumLength: 64, ErrorMessage = "Invalid license key format", MinimumLength = 64)]
        public string LicenseKey {
            get => _LicenseKey;
            set {
                SetProperty(ref _LicenseKey, value, validate: true);
                OnPropertyChanged(nameof(CanLogin));
            }
        }

        protected string _LicenseKey = string.Empty;

        [RegexStringValidator(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$")]
        [MinLength(3, ErrorMessage = "E-Mail address too short")]
        public string Email {
            get => _Email;
            set {
                SetProperty(ref _Email, value, validate: true);
                OnPropertyChanged(nameof(CanLogin));
            }
        }

        protected string _Email = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Password))]
        [NotifyPropertyChangedFor(nameof(CanLogin))]
        protected string _PasswordText = string.Empty;

        [RegexStringValidator(@"^(?=.*?[A-Z])(?=.*?[a-z])(?=.*?[0-9]).{5,}$")]
        [StringLength(maximumLength: 30, ErrorMessage = "Password must be betweeen 5 and 15 characters long", MinimumLength = 5)]
        public string Password {
            get => _Password;
            set {
                SetProperty(ref _Password, value, validate: true);
                OnPropertyChanged(nameof(CanLogin));
            }
        }

        protected string _Password = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotReadOnly))]
        [NotifyPropertyChangedFor(nameof(CanLogin))]
        protected bool _IsReadOnly = false;

        public bool IsNotReadOnly {
            get { return !IsReadOnly; }
        }

        public bool CanLogin {
            get {
                return !IsReadOnly && !HasErrors 
                    && !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(PasswordText) && !string.IsNullOrWhiteSpace(LicenseKey);
            }
        }

        public BunnyConnector Connector { get; }

        public LoginViewModel(BunnyConnector connector, string licenseKey, string email) {
            Connector = connector;
            LicenseKey = licenseKey;
            Email = email;
            ErrorsChanged += OnErrorsChanged;
        }

        private void OnErrorsChanged(object? sender, DataErrorsChangedEventArgs e) {
            OnPropertyChanged(nameof(CanLogin));
        }

        [RelayCommand]
        protected async Task LoginAsync() {
            if(HasErrors) {
                return;
            }

            IsReadOnly = true;

            BunnyResult loginResult = await Connector.LoginAsync(LicenseKey, Email, Password.ToSHA256Hash());
            if(loginResult.Success) {
                OnLogin?.Invoke(this, EventArgs.Empty);
            } else {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: "Unable to log into account. " + (loginResult.HasFailReason ? loginResult.FailReason + "." : "An unknown error ocurred."),
                    buttons: BunnyButtons.Ok);

                IsReadOnly = false;
            }
        }

        [RelayCommand]
        protected void NavigateToRegister() {
            OnNavigateToRegister?.Invoke(this, EventArgs.Empty);
        }
    }
}