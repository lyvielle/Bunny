using Bunny.ViewModels;
using System.Windows.Controls;

namespace Bunny.Views {
    public partial class LoginView : UserControl {
        public LoginView() {
            InitializeComponent();
        }

        private void OnLoginClicked(object sender, System.Windows.RoutedEventArgs e) {
            if(DataContext is LoginViewModel loginViewModel) {
                loginViewModel.Password = passwordBox.Password;
                loginViewModel.PasswordText = passwordBox.Text;
            }
        }

        private void OnPasswordChanged(object sender, System.Windows.RoutedEventArgs e) {
            if(DataContext is LoginViewModel loginViewModel) {
                loginViewModel.Password = passwordBox.Password;
                loginViewModel.PasswordText = passwordBox.Text;
            }
        }
    }
}