using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    [ObservableObject]
    public partial class BunnyPasswordInputBox : FluentWindow {

        public bool UsePassword { get; protected set; } = false;
        public string Password { get; protected set; } = string.Empty;
        
        public BunnyPasswordInputBox() {
            Owner = Application.Current.MainWindow;
            Initialized += OnInputBoxInitialized;
            InitializeComponent();
        }

        private void OnInputBoxInitialized(object? sender, EventArgs e) {
            InvalidateMeasure();
            InvalidateVisual();

            Width = MaxWidth;
            Height = MaxHeight;
        }

        [RelayCommand]
        protected void Ok() {
            UsePassword = !string.IsNullOrWhiteSpace(Password);
            Close();
        }

        [RelayCommand]
        protected void Cancel() {
            UsePassword = false;
            Close();
        }

        [RelayCommand]
        protected void ResetPassword() {
            Password = string.Empty;
            passwordBox.Password = string.Empty;
        }

        private void OnPasswordInputChanged(object sender, System.Windows.RoutedEventArgs e) {
            Password = passwordBox.Password;
        }

        public static bool ShowDialog(out string passwordText) {
            BunnyPasswordInputBox inputBox = new();
            inputBox.ShowDialog();

            passwordText = inputBox.Password;
            return inputBox.UsePassword;
        }
    }
}