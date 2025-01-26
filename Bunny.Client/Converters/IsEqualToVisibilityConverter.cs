using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Bunny.Converters {
    public class IsEqualToVisibilityConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if(value == null) {
                return Visibility.Collapsed;
            }

            if(value is bool boolVal && bool.TryParse(parameter?.ToString() ?? string.Empty, out bool boolRes)) {
                if(boolVal == boolRes) {
                    return Visibility.Visible;
                } else {
                    return Visibility.Collapsed;
                }
            }

            if(value.Equals(parameter)) {
                return Visibility.Visible;
            } else {
                return Visibility.Collapsed;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotImplementedException();
        }
    }
}