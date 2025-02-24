using Bunny.Models;
using Bunny.Shared.Extensions;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;

namespace Bunny {
    public partial class App : Application {
        public class NotificationIcon {
            protected static readonly ImageSourceConverter _ImageSourceConverter = new();

            public static readonly NotificationIcon Info = new("/Bunny;component/Resources/info-icon.png");

            public Uri IconUri { get; }
            public BitmapImage Image { get; }

            protected string _IconUriPath;

            protected NotificationIcon(string iconUri) {
                if(!iconUri.StartsWith("pack://application:,,,")) {
                    iconUri = "pack://application:,,," + iconUri;
                }

                _IconUriPath = iconUri;

                IconUri = new Uri(_IconUriPath, UriKind.RelativeOrAbsolute);
                Image = new BitmapImage(IconUri);
            }

            protected ImageSource? _ImageSource = null;
            public ImageSource? GetImageSource() {
                return _ImageSource ??= _ImageSourceConverter.ConvertFromString(_IconUriPath) as ImageSource;
            }
        }

        private void OnAppStart(object sender, StartupEventArgs e) {
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            SetAppTheme(BunnyTheme.Light);

            string[] cmdArgs = Environment.GetCommandLineArgs();
            if(cmdArgs.Any(x => x.Equals("--generate-hwid", StringComparison.CurrentCultureIgnoreCase))) {
                byte[] idBytes = new byte[4];
                Random.Shared.NextBytes(idBytes);

                FileInfo fInfo = new($"./hwid-{idBytes.ByteArrayToString()}.txt");

                File.WriteAllText(fInfo.FullName, HwidGenerator.GetCurrentHwid());
                Process.Start("explorer.exe", fInfo.Directory!.FullName);

                return;
            }

            var view = new MainWindowView();
            var viewModel = new MainWindowViewModel(view.Dispatcher);

            view.DataContext = viewModel;
            view.ShowDialog();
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

        private void OnAppExit(object sender, ExitEventArgs e) { }
    }
}