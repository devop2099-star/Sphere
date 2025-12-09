using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;


namespace Sphere.WPF.Converters
{
    public class BoolToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isOwnMessage)
            {
                return isOwnMessage
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E1F5FE"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F1F1"));
            }
            return Brushes.LightGray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
