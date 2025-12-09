using Sphere.Core.Entities;
using System.Windows;
using System.Windows.Controls;

namespace Sphere.WPF.Selectors
{
    public class TipoMensajeTemplateSelector : DataTemplateSelector
    {
        public DataTemplate TextoTemplate { get; set; }
        public DataTemplate ImagenTemplate { get; set; }
        public DataTemplate ArchivoTemplate { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is MensajeModel mensaje)
            {
                // Cambiamos el switch para usar el string ContentTypeName
                switch (mensaje.ContentTypeName?.ToLower())
                {
                    case "imagen":
                        return ImagenTemplate;
                    case "documento": // O "archivo"
                        return ArchivoTemplate;
                    case "texto":
                    default:
                        return TextoTemplate;
                }
            }
            return base.SelectTemplate(item, container);
        }
    }
}
