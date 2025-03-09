using Bunny.Models;
using Bunny.Views;
using System.Diagnostics;
using System.Text;
using System.Windows.Threading;

namespace Bunny.Extensions {
    public static class ExceptionExtensions {
        private static readonly char[] MessageEndingCharacters = [',', '.', '?', '!'];
        public static void ShowError(this Exception exception, string message = "", bool includeExceptionMessage = true, Dispatcher? dispatcher = null) {
            StringBuilder stringBuilder = new();
            if(!string.IsNullOrWhiteSpace(message)) {
                stringBuilder.Append(message);

                if(!MessageEndingCharacters.Any(message.EndsWith)) {
                    stringBuilder.Append('.');
                }
            }

            if(includeExceptionMessage && !string.IsNullOrWhiteSpace(exception.Message)) {
                if(stringBuilder.Length > 0) {
                    stringBuilder.Append(' ');
                }

                stringBuilder.Append(exception.Message);
                if(!MessageEndingCharacters.Any(exception.Message.EndsWith)) {
                    stringBuilder.Append('.');
                }
            }

            if(stringBuilder.Length == 0) {
                stringBuilder.Append("An unknown error occurred.");
            }

            void showErrorMessageBox() {
                Debug.WriteLine(exception);
                BunnyMessageBox.ShowDialog(
                    title: "Error",
                    description: stringBuilder.ToString(),
                    buttons: BunnyButtons.Ok);
            }

            if(dispatcher != null) {
                dispatcher.Invoke(showErrorMessageBox);
            } else {
                showErrorMessageBox();
            }
        }
    }
}