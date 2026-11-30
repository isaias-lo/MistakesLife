#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Los íconos de cada trabajo (D15-3d): emojis de Twemoji guardados como imágenes en
    /// Resources/Iconos (licencia en Licencias/Twemoji-Iconos.md). Los paquetes dicen el emoji
    /// (campo "icono") y aquí se busca su imagen, porque las letras del juego no traen emojis
    /// de color. Decisión de Isaias del 30-11-2026: emojis ahora, íconos propios después.
    /// </summary>
    public static class Emoji
    {
        private const string Folder = "Iconos/";

        private static readonly Dictionary<string, Texture2D?> Loaded = new Dictionary<string, Texture2D?>();

        /// <summary>El nombre del archivo de un emoji: sus códigos en hexadecimal sin el FE0F, unidos por "-" (💻 → "1f4bb").</summary>
        public static string FileName(string emoji)
        {
            var codes = new List<string>();
            for (int i = 0; i < emoji.Length; i += char.IsSurrogatePair(emoji, i) ? 2 : 1)
            {
                int code = char.ConvertToUtf32(emoji, i);
                if (code != 0xFE0F)
                {
                    codes.Add(code.ToString("x"));
                }
            }

            return string.Join("-", codes);
        }

        /// <summary>La imagen del emoji, o null si falta (la prueba del núcleo avisa antes).</summary>
        public static Texture2D? Get(string emoji)
        {
            if (Loaded.TryGetValue(emoji, out Texture2D? texture))
            {
                return texture;
            }

            texture = Resources.Load<Texture2D>(Folder + FileName(emoji));
            if (texture == null)
            {
                Debug.LogWarning($"Falta el ícono {Folder}{FileName(emoji)}.png del emoji {emoji}.");
            }

            Loaded[emoji] = texture;
            return texture;
        }
    }
}
