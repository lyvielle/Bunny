using Bunny.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    [ObservableObject]
    public partial class BunnyRenameBox : FluentWindow {

        [ObservableProperty]
        protected string _OldMediaName = string.Empty;

        [ObservableProperty, NotifyPropertyChangedFor(nameof(CanRenameMedia))]
        protected string _NewMediaName = string.Empty;

        public bool UpdatedMediaName { get; protected set; } = false;
        public bool CanRenameMedia {
            get {
                return !string.IsNullOrWhiteSpace(NewMediaName) && NewMediaName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
            }
        }

        public BunnyRenameBox(string originalMediaName) {
            OldMediaName = originalMediaName;
            NewMediaName = originalMediaName;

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

        public static bool ShowDialog(string originalMediaName, out string newMediaName) {
            BunnyRenameBox renameBox = new(originalMediaName);
            renameBox.ShowDialog();

            newMediaName = renameBox.NewMediaName;
            return renameBox.UpdatedMediaName;
        }

        [RelayCommand]
        protected void Restore() {
            NewMediaName = OldMediaName;
        }

        [RelayCommand]
        protected void Cancel() {
            UpdatedMediaName = false;
            Close();
        }

        [RelayCommand]
        protected void Ok() {
            string? fileExtension = Path.GetExtension(OldMediaName);
            if(!string.IsNullOrWhiteSpace(fileExtension) && !NewMediaName.EndsWith(fileExtension)) {
                BunnyButton? bunnyResult = BunnyMessageBox.ShowDialog(
                    title: "Warning",
                    description: "Changing the file extension could make the file invalid. Are you sure you want to change it?",
                    buttons: BunnyButtons.YesNo);
                if(bunnyResult != BunnyButton.Yes) {
                    return;
                }
            }

            if(CanRenameMedia) {
                UpdatedMediaName = true;
            }

            Close();
        }
    }
}