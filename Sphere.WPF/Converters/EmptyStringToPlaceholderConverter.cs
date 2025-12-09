using System.Globalization;
using System.Windows.Data;

namespace Sphere.WPF.Converters
{
    public class EmptyStringToPlaceholderConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string input = value as string;
            string placeholder = parameter as string;

            if (string.IsNullOrWhiteSpace(input))
            {
                return placeholder ?? string.Empty;
            }

            return input;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
