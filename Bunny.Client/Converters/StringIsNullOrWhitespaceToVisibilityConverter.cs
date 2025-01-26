using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Bunny.Converters {
    public class StringIsNullOrWhitespaceToVisibilityConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if(value is string stringValue && !string.IsNullOrWhiteSpace(stringValue)) {
                return Visibility.Collapsed;
            }

            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotImplementedException();
        }
    }
}