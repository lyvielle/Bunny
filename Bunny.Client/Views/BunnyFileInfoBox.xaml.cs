using Bunny.Models;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Wpf.Ui.Controls;

namespace Bunny.Views {
    public partial class BunnyFileInfoBox : FluentWindow {

        public BunnyFileInfo FileInfo { get; }
        public string FileTitle { get; }

        public RelayCommand OkCommand { get; }
        public RelayCommand OpenLocalFileCommand { get; }

        public BunnyFileInfoBox(BunnyFileInfo fileInfo) {
            FileInfo = fileInfo;
            FileTitle = fileInfo.Media.FileName.Length > 20 
                ? fileInfo.Media.FileName[..20] + "..."
                : fileInfo.Media.FileName;

            OkCommand = new RelayCommand(Ok);
            OpenLocalFileCommand = new RelayCommand(OpenLocalFile);

            Owner = Application.Current.MainWindow;
            InitializeComponent();
        }

        protected void Ok() {
            Close();
        }

        protected void OpenLocalFile() {
            if(FileInfo.ExistsLocally) {
                string? directoryPath = Path.GetDirectoryName(FileInfo.LocalPath);
                if(string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath)) {
                    return;
                }

                Process.Start("explorer.exe", directoryPath);
            }
        }
    }
}