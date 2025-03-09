using Bunny.Models;
using Bunny.Views;
using System.Text;
using System.Windows.Threading;

namespace Bunny.Extensions {
    public static class BunnyResultExtensions {

        private static readonly char[] MessageEndingCharacters = [',', '.', '?', '!'];
        public static void ShowResultMessage(this BunnyResult result, string message = "", string fallbackReason = "", Dispatcher? dispatcher = null) {
            StringBuilder stringBuilder = new();
            if(!string.IsNullOrWhiteSpace(message)) {
                stringBuilder.Append(message);

                if(!MessageEndingCharacters.Any(message.EndsWith)) {
                    stringBuilder.Append('.');
                }
            }

            if(result.HasReason) {
                stringBuilder.Append(' ');
                stringBuilder.Append(result.Reason);

                if(!MessageEndingCharacters.Any(result.Reason.EndsWith)) {
                    stringBuilder.Append('.');
                }
            } else if(!string.IsNullOrWhiteSpace(fallbackReason)) {
                stringBuilder.Append(' ');
                stringBuilder.Append(fallbackReason);

                if(!MessageEndingCharacters.Any(fallbackReason.EndsWith)) {
                    stringBuilder.Append('.');
                }
            }

            string title = result.Success ? "Success" : "Error";

            void showErrorMessageBox() {
                BunnyMessageBox.ShowDialog(
                title: title,
                description: stringBuilder.ToString(),
                buttons: BunnyButtons.Ok);
            }

            if(dispatcher != null) {
                dispatcher.Invoke(showErrorMessageBox);
            } else {
                showErrorMessageBox();
            }
        }

        /// <summary>
        /// Returns if there is an error and It's shown
        /// </summary>
        /// <param name="result"></param>
        /// <param name="message"></param>
        /// <returns></returns>
        public static bool ShowErrorIfNotSuccessful(this BunnyResult result, string message = "", string fallbackReason = "", Dispatcher? dispatcher = null) {
            if(result.Success) {
                return false;
            }

            result.ShowResultMessage(message, fallbackReason, dispatcher);
            return true;
        }
    }
}