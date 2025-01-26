using Bunny.Models;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    public partial class BunnyMessageBox : FluentWindow {
        public string Description { get; }
        public IReadOnlyList<BunnyButton> Buttons { get; }

        public BunnyButton? ButtonResult { get; protected set; } = default;

        public IRelayCommand<BunnyButton> BunnyButtonCommand { get; }

        public BunnyMessageBox(string title, string description, BunnyButton[] buttons) {
            Description = description;
            Buttons = new List<BunnyButton>(buttons);
            BunnyButtonCommand = new RelayCommand<BunnyButton>(OnBunnyButtonClicked);

            Owner = Application.Current.MainWindow;
            InitializeComponent();
            Title = title;
        }

        public new BunnyButton? ShowDialog() {
            base.ShowDialog();
            return ButtonResult;
        }

        public static BunnyButton? ShowDialog(string title, string description, BunnyButton[] buttons) {
            return new BunnyMessageBox(title, description, buttons).ShowDialog();
        }

        private void OnBunnyButtonClicked(BunnyButton? bunnyButton) {
            ButtonResult = bunnyButton;
            Close();
        }
    }
}