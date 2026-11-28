#nullable enable

using MistakesLife.Core.Content;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Carga el contenido del juego desde el archivo único de paquetes
    /// (Assets/MistakesLife/Resources/packs.bundle.json, lo crea tools/MistakesLife.UnityExport).
    /// </summary>
    public static class CoreLoader
    {
        /// <summary>Nombre del archivo dentro de Resources, sin extensión.</summary>
        public const string BundleResource = "packs.bundle";

        public static ContentDatabase LoadContent()
        {
            TextAsset? asset = Resources.Load<TextAsset>(BundleResource);
            if (asset == null)
            {
                throw new System.InvalidOperationException(
                    "Falta packs.bundle.json. Usa el menú MistakesLife > Actualizar núcleo y paquetes.");
            }

            ContentDatabase content = PackLoader.LoadBundle(PackBundle.FromJson(asset.text));

            // La gente de fondo (sin nadie del mundo detrás) se parece a la del primer país con caras.
            foreach (CountryDefinition country in content.Countries)
            {
                if (country.Faces != null)
                {
                    PersonBuilder.People = country.Faces;
                    break;
                }
            }

            return content;
        }
    }
}
