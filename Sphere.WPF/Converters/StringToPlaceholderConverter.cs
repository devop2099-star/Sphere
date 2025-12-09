using System.Globalization;
using System.Windows.Data;

namespace Sphere.WPF.Converters
{
    public class StringToPlaceholderConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // El placeholder (ej: "Escribe aquí...") se pasa como parámetro desde el XAML.
            string placeholder = parameter as string;

            // Si el valor que llega del ViewModel es nulo o vacío,
            // mostramos el texto del placeholder.
            if (value is string str && !string.IsNullOrEmpty(str))
            {
                return value; // Devuelve el texto real si no está vacío.
            }

            return placeholder; // Devuelve el placeholder si está vacío.
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string placeholder = parameter as string;
            string currentText = value as string;

            // Si el texto en el TextBox es igual al placeholder,
            // guardamos una cadena vacía en el ViewModel.
            if (currentText == placeholder)
            {
                return string.Empty;
            }

            return currentText; // Devuelve el texto que el usuario escribió.
        }
    }
}
