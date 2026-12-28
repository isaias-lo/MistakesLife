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
            importer.anisoLevel = 4;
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
