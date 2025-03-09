using System.Runtime.Versioning;
using Bunny.Models;
using Bunny.Shared.Extensions;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using Bunny.Views;
using Bunny.ViewModels;

[assembly: SupportedOSPlatform("windows")]
namespace Bunny {
    public partial class App : Application {
        protected IDisposable? _AppDisposable = null;

        private void OnAppStart(object sender, StartupEventArgs e) {
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            SetAppTheme(BunnyTheme.Light);

            string[] cmdArgs = Environment.GetCommandLineArgs();
            for(int i = 0; i < cmdArgs.Length; i++) {
                if(cmdArgs[i].Equals("--generate-hwid", StringComparison.CurrentCultureIgnoreCase)) {
                    #region Start Generate Hwid Routine
                    StartRoutineGenerateHwid();
                    return;
                    #endregion
                }

                if(cmdArgs[i].Equals("--upload-public", StringComparison.CurrentCultureIgnoreCase)) {
                    #region Start Upload File Routine
                    if(cmdArgs.Length - 1 < i + 1) {
                        Console.Error.WriteLine("Missing file path argument after --upload-public");
                        return;
                    }

                    string filePath = cmdArgs[i + 1];
                    if(!File.Exists(filePath)) {
                        Console.Error.WriteLine($"File not found '{filePath}'");
                        return;
                    }

                    StartRoutineUploadFilePublic(filePath);
                    return;
                    #endregion
                }
            }

            StartRoutineStartBunny();
        }

        private void StartRoutineStartBunny() {
            var view = new MainWindowView();
            var viewModel = new MainWindowViewModel(view.Dispatcher);

            _AppDisposable = viewModel;

            view.DataContext = viewModel;
            view.ShowDialog();
        }

        private static void StartRoutineGenerateHwid() {
            byte[] idBytes = new byte[4];
            Random.Shared.NextBytes(idBytes);

            FileInfo fInfo = new($"./hwid-{idBytes.ByteArrayToString()}.txt");

            Console.WriteLine($"Generating HWID file at '{fInfo.FullName}'...");

            File.WriteAllText(fInfo.FullName, HwidGenerator.GetCurrentHwid());

            Console.WriteLine("Generated");
            
            Process.Start("explorer.exe", fInfo.Directory!.FullName);
        }

        private void StartRoutineUploadFilePublic(string filePath) {
            FileInfo fileInfo = new(filePath);
            if(!fileInfo.Exists) {
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: "File does not exist.",
                    buttons: BunnyButtons.Ok);
                return;
            }

            var view = new SingleUploadView();
            var viewModel = new SingleUploadViewModel(view.Dispatcher, fileInfo);

            _AppDisposable = viewModel;

            view.SetViewModel(viewModel);
            Task.Run(viewModel.InitializeAsync);

            view.ShowDialog();
        }

        private void OnAppExit(object sender, ExitEventArgs e) { 
            _AppDisposable?.Dispose();
        }

        public static void SetAppTheme(BunnyTheme theme) {
            //BunnyThemeManager.SetAppTheme(app: Current, theme); ToDo: Fix
            switch(theme) {
                case BunnyTheme.Light:
                    ApplicationAccentColorManager.Apply(Color.FromArgb(0xFF, 0xFA, 0xDB, 0xE0), ApplicationTheme.Light);
                    break;

                    case BunnyTheme.Dark:
                    ApplicationAccentColorManager.Apply(Color.FromArgb(0xFF, 0xFA, 0xDB, 0xE0), ApplicationTheme.Dark);
                    break;
            }
        }

        #region CRASH HANDLING

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e) {
            if(e.IsTerminating && e.ExceptionObject is Exception ex) {
                var dateTime = DateTime.Now;
                File.WriteAllText(
                    $"./crash-report-{dateTime:MM}{dateTime:dd}{dateTime:yyyy}{dateTime:HH}{dateTime:mm}{dateTime:ss}.log",
                    BuildTerminatingCrashText(ex));
            }
        }

        private static string BuildTerminatingCrashText(Exception ex) {
            var crashText = $"""
                    [TERMINATING EXCEPTION THROWN]
                    Type = {ex.GetType().Name}
                    Message = {ex.Message}
                    StackTrace:
                    {ex.StackTrace}
                    """;

            if(ex.InnerException != null) {
                crashText = BuildCrashTextInternal(ex.InnerException, crashText, 1);
            }

            return crashText;
        }

        private static string BuildCrashTextInternal(Exception ex, string crashText, int counter) {
            string newText = $"""
                [Inner Exception {counter}]
                Type = {ex.GetType().Name}
                Message = {ex.Message}
                StackTrace:
                {ex.StackTrace}
                """;

            crashText += "\n\n" + newText;
            if(ex.InnerException != null) {
                crashText = BuildCrashTextInternal(ex.InnerException, crashText, counter + 1);
            }

            return crashText;
        }

        #endregion
    }
}