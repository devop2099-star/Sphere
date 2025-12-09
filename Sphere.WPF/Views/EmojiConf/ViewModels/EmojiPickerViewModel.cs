using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sphere.Core.Entities;
using Sphere.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;

namespace Sphere.WPF.Views.EmojiConf.ViewModels
{
    public partial class EmojiPickerViewModel : ObservableObject
    {
        public Action<string>? EmojiSeleccionado;

        public ObservableCollection<EmojiModel> Emojis { get; } = new();

        public EmojiPickerViewModel()
        {
            var emojiService = new EmojiService();

            // *** ESTE ASSEMBLY ES CRÍTICO ***
            Assembly assembly = Assembly.GetExecutingAssembly(); // o el assembly donde están los emojis

            var todosLosEmojis = emojiService.CargarEmojisDesdeRecursos(assembly);

            Debug.WriteLine($"[DEBUG] Total de emojis para mostrar: {todosLosEmojis.Count}");

            foreach (var emoji in todosLosEmojis)
            {
                Emojis.Add(emoji);
            }
        }

        [RelayCommand]
        private void SeleccionarEmoji(EmojiModel? emoji)
        {
            if (emoji != null)
            {
                var partes = emoji.EmojiCharacter.Split('_');
                var textoAInsertar = partes.Length > 1 ? partes[1] : partes[0];
                EmojiSeleccionado?.Invoke(textoAInsertar);
            }
        }
    }
}
