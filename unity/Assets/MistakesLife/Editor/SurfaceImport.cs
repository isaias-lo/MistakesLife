#nullable enable

using UnityEditor;
using UnityEngine;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Cómo guarda Unity los dibujos de Resources/Superficies: son números (relieve y manchas), no colores, se
    /// repiten sin costura y se miran de lado sin emborronarse.
    /// </summary>
    public sealed class SurfaceImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Superficies/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            // El filtro para lo que se mira de lado sirve en pisos y muros, que usan el lugar y no las coordenadas del
            // modelo. En la ropa y las hojas no: donde esas coordenadas saltan, el dibujo por programa de GitHub (sin
            // tarjeta gráfica) recorría la imagen entera por cada punto y una foto carnet demoraba más de 7 minutos.
            bool byModel = assetPath.Contains("/gente.") || assetPath.EndsWith("/tela.png") || assetPath.EndsWith("/ramas.png");
            importer.anisoLevel = byModel ? 1 : 4;
            if (assetPath.EndsWith("/ramas.png"))
            {
                // Las hojas sí son color, no se repiten y de lejos no deben ralearse.
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipMapsPreserveCoverage = true;
            }
        }
    }
}
