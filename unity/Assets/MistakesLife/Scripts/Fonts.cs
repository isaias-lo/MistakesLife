#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las letras del juego para TextMeshPro. Los archivos .ttf están en
    /// Resources/Fuentes (todas de Google Fonts, con licencia OFL: ver la carpeta Licencias).
    /// Cada letra se convierte en una fuente de TextMeshPro la primera vez que se usa,
    /// así no hay que preparar nada a mano en el editor.
    /// Para cambiar una letra basta reemplazar su archivo .ttf (con el mismo nombre).
    /// Identidad aprobada por Isaias el 29-11-2026 (docs/diseno-juego.md, "Identidad visual"):
    /// Archivo Black para titulares, Source Serif 4 para el texto e IBM Plex Mono para fechas,
    /// horas y montos.
    /// </summary>
    public static class Fonts
    {
        private const string Folder = "Fuentes/";

        private static readonly Dictionary<Face, TMP_FontAsset?> Loaded = new Dictionary<Face, TMP_FontAsset?>();

        /// <summary>Los archivos de cada letra (sin ".ttf").</summary>
        public static readonly IReadOnlyDictionary<Face, string> Files = new Dictionary<Face, string>
        {
            { Face.Body, "SourceSerif4-Regular" },
            { Face.Title, "ArchivoBlack-Regular" },
            { Face.Mono, "IBMPlexMono-Regular" },
            { Face.Hand, "GochiHand-Regular" },
        };

        /// <summary>La versión gruesa del texto normal, para lo que va en negrita.</summary>
        public const string BodyBold = "SourceSerif4-Bold";

        /// <summary>La versión gruesa de la letra de máquina (fichas de expediente, timbre, franjas).</summary>
        public const string MonoBold = "IBMPlexMono-SemiBold";

        /// <summary>La fuente de TextMeshPro de esa letra, o null si falta su archivo (se usa la de TextMeshPro).</summary>
        public static TMP_FontAsset? Get(Face face)
        {
            // "Todo en letra impresa" (Configuración, Ver mejor): sin letra a mano, ni en notas cortas.
            if (face == Face.Hand && Settings.PrintedOnly)
            {
                return Get(Face.Body);
            }

            if (Loaded.TryGetValue(face, out TMP_FontAsset? asset))
            {
                return asset;
            }

            asset = Create(Files[face]);
            string? boldFile = face == Face.Body ? BodyBold : face == Face.Mono ? MonoBold : null;
            if (asset != null && boldFile != null)
            {
                // La negrita usa la letra gruesa de verdad, no una engordada a la fuerza.
                TMP_FontAsset? bold = Create(boldFile);
                if (bold != null && asset.fontWeightTable != null && asset.fontWeightTable.Length > 7)
                {
                    // La posición 7 de la tabla es el peso 700 (negrita).
                    asset.fontWeightTable[7].regularTypeface = bold;
                }
            }

            if (asset != null && face != Face.Body)
            {
                // Si a una letra le falta un signo (por ejemplo, un emoji), lo dibuja la normal.
                TMP_FontAsset? body = Get(Face.Body);
                if (body != null)
                {
                    asset.fallbackFontAssetTable = new List<TMP_FontAsset> { body };
                }
            }

            Loaded[face] = asset;
            return asset;
        }

        /// <summary>
        /// Pone en vivo la letra que toca a los textos a mano que ya están en pantalla: la impresa si el jugador
        /// eligió "Todo en letra impresa", la de mano si no.
        /// </summary>
        public static void RefreshHand(Transform root)
        {
            TMP_FontAsset? font = Get(Face.Hand);
            if (font == null)
            {
                return;
            }

            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.gameObject.name == UiFactory.HandLabel)
                {
                    label.font = font;
                }
            }
        }

        private static readonly Dictionary<string, TMP_FontAsset?> LoadedFiles = new Dictionary<string, TMP_FontAsset?>();

        /// <summary>
        /// Las letras propias de cada marca de app (D15-3d, identidad propia de cada app): el
        /// titular y el texto. Vacante usa Figtree, Laburo y Mercado Space Grotesk y Flechazo Fraunces (Google Fonts, OFL; Fraunces
        /// fijada en peso 700 y 600 desde su archivo variable).
        /// Los montos siguen en IBM Plex Mono, como en todo el juego.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string Title, string Body)> Brands = new Dictionary<string, (string Title, string Body)>
        {
            { "vacante", ("Figtree-ExtraBold", "Figtree-SemiBold") },
            { "laburo", ("SpaceGrotesk-Bold", "SpaceGrotesk-Medium") },
            { "llamadas", ("Figtree-ExtraBold", "Figtree-SemiBold") },
            { "flechazo", ("Fraunces-Bold", "Fraunces-SemiBold") },
            { "mercado", ("SpaceGrotesk-Bold", "SpaceGrotesk-Medium") },
            // Las páginas web sencillas (el portal de empleo sin la app): una letra común de sitio.
            { "web", ("Figtree-ExtraBold", "Figtree-SemiBold") },
        };

        /// <summary>La letra de titular (<paramref name="title"/>) o de texto de una marca, o null si no tiene propia.</summary>
        public static TMP_FontAsset? Brand(string brand, bool title)
        {
            if (!Brands.TryGetValue(brand, out (string Title, string Body) files))
            {
                return null;
            }

            string file = title ? files.Title : files.Body;
            if (LoadedFiles.TryGetValue(file, out TMP_FontAsset? asset))
            {
                return asset;
            }

            asset = Create(file);
            TMP_FontAsset? body = Get(Face.Body);
            if (asset != null && body != null)
            {
                // Lo que la letra de la marca no tenga, lo dibuja la normal del juego.
                asset.fallbackFontAssetTable = new List<TMP_FontAsset> { body };
            }

            LoadedFiles[file] = asset;
            return asset;
        }

        private static TMP_FontAsset? Create(string file)
        {
            Font? font = Resources.Load<Font>(Folder + file);
            if (font == null)
            {
                Debug.LogError($"Falta la letra {Folder}{file}.ttf en Resources.");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font);
            asset.name = file;
            return asset;
        }
    }
}
