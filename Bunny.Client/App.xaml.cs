using System.IO;
using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;

namespace Bunny {
    public partial class App : Application {
        private void OnAppStart(object sender, StartupEventArgs e) {
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            ApplicationAccentColorManager.Apply(Color.FromArgb(0xFF, 0xFA, 0xDB, 0xE0), ApplicationTheme.Light);

            var view = new MainWindowView();
            var viewModel = new MainWindowViewModel(view.Dispatcher);

            view.DataContext = viewModel;
            view.ShowDialog();
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e) {
            if(e.IsTerminating && e.ExceptionObject is Exception ex) {
                var dateTime = DateTime.Now;
                File.WriteAllText(
                    $"./crash-report-{dateTime:MM}{dateTime:dd}{dateTime:yyyy}{dateTime:HH}{dateTime:mm}{dateTime:ss}.log",
                    BuildTerminatingCrashText(ex));
            }
        }

        private string BuildTerminatingCrashText(Exception ex) {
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

        private string BuildCrashTextInternal(Exception ex, string crashText, int counter) {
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

        private void OnAppExit(object sender, ExitEventArgs e) { }
    }
}