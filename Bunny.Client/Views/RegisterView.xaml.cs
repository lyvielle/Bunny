using Bunny.ViewModels;
using System.Windows.Controls;

namespace Bunny.Views {
    public partial class RegisterView : UserControl {
        public RegisterView() {
            InitializeComponent();
        }

        private void OnRegisterClicked(object sender, System.Windows.RoutedEventArgs e) {
            if(DataContext is RegisterViewModel registerViewModel) {
                registerViewModel.Password = passwordBox.Password;
                registerViewModel.PasswordText = passwordBox.Text;
            }
        }

        private void OnPasswordChanged(object sender, System.Windows.RoutedEventArgs e) {
            if(DataContext is RegisterViewModel registerViewModel) {
                registerViewModel.Password = passwordBox.Password;
                registerViewModel.PasswordText = passwordBox.Text;
            }
        }
    }
}