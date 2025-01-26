using System.Windows.Controls;

namespace Bunny.Views {
    public partial class ErrorView : UserControl {
        
        public string ErrorMessage { get; set; } = string.Empty;
        
        public ErrorView(string errorMessage) {
            ErrorMessage = errorMessage;
            InitializeComponent();
        }
    }
}