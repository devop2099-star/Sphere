using Sphere.Core.Entities;
using System.Diagnostics;
using System.Reflection;

namespace Sphere.Services
{
    public class EmojiService
    {
        public List<EmojiModel> CargarEmojisDesdeRecursos(Assembly assembly)
        {
            var listaEmojis = new List<EmojiModel>();

            try
            {
                if (assembly == null)
                    return listaEmojis;

                var nombreBase = assembly.GetName().Name;
                var prefijoRecurso = $"{nombreBase}.Emojis.";

                var nombresRecursos = assembly.GetManifestResourceNames()
                    .Where(r =>
                        r.StartsWith(prefijoRecurso, StringComparison.OrdinalIgnoreCase) &&
                        r.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
                    );

                Debug.WriteLine($"[DEBUG] Buscando recursos con el prefijo: '{prefijoRecurso}'");
                Debug.WriteLine($"[DEBUG] Se encontraron {nombresRecursos.Count()} recursos de emoji.");

                foreach (var nombreRecurso in nombresRecursos)
                {
                    // ruteo correcto del recurso embebido
                    string rutaRelativa = nombreRecurso.Substring(nombreBase.Length + 1).Replace(".", "/");

                    int ultimoSlash = rutaRelativa.LastIndexOf('/');
                    if (ultimoSlash != -1)
                    {
                        rutaRelativa = rutaRelativa.Substring(0, ultimoSlash) + "." +
                                       rutaRelativa.Substring(ultimoSlash + 1);
                    }

                    var nombreArchivo = Path.GetFileNameWithoutExtension(nombreRecurso);

                    listaEmojis.Add(new EmojiModel
                    {
                        EmojiCharacter = nombreArchivo,
                        FilePath = new Uri($"pack://application:,,,/{nombreBase};component/{rutaRelativa}")
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Ocurrió una excepción al cargar los emojis desde recursos: {ex.Message}");
            }

            Debug.WriteLine($"[DEBUG] Se cargaron exitosamente {listaEmojis.Count} emojis a la lista final.");
            return listaEmojis;
        }
    }
}
