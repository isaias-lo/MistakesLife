#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>Piezas de "Tu terapia" (D8-4b): la tira del ánimo mes a mes y las estrellas de una persona.</summary>
    public static partial class Pieces
    {
        /// <summary>Ancho de un mes en la tira del ánimo.</summary>
        private const int MoodCellWidth = 150;

        /// <summary>Lado de la cara del ánimo.</summary>
        private const float MoodFaceSize = 64f;

        /// <summary>Lado de una estrella.</summary>
        private const float StarSize = 32f;

        /// <summary>
        /// Tu ánimo mes a mes (idea 72, como Daylio): una casilla por mes con su cara, su palabra (la cara
        /// nunca va sola), el mes y a cuántas sesiones fuiste. El último mes lleva el borde amarillo.
        /// </summary>
        /// <param name="months">Cada mes: la cara (emoji), la palabra, si es malo o bueno (para el color de la palabra), el mes, las sesiones y si es el último.</param>
        public static RectTransform MoodStrip(Transform parent, IReadOnlyList<(string Face, string Word, int Tone, string Month, string Sessions, bool Now)> months)
        {
            RectTransform strip = Line(parent, "Animo mes a mes");
            HorizontalLayoutGroup layout = strip.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.UpperLeft;
            foreach (var month in months)
            {
                RectTransform cell = Stack(strip, "Mes", 6);
                VerticalLayoutGroup column = cell.GetComponent<VerticalLayoutGroup>();
                column.padding = new RectOffset(8, 8, 14, 14);
                column.childAlignment = TextAnchor.UpperCenter;
                column.childForceExpandWidth = false;
                LayoutElement size = cell.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.minWidth = MoodCellWidth;
                Image back = cell.gameObject.AddComponent<Image>();
                back.sprite = month.Now ? Frame : Straight;
                back.type = Image.Type.Sliced;
                back.color = month.Now ? Theme.YoursInk : Theme.Card;
                back.raycastTarget = false;

                EmojiIcon(cell, month.Face, MoodFaceSize);
                Color tone = month.Tone < 0 ? Theme.Bad : month.Tone > 0 ? Theme.Good : Theme.MutedInk;
                TextMeshProUGUI word = UiFactory.Label(cell, month.Word, TextSize.Note, tone, FontStyles.Bold);
                word.alignment = TextAlignmentOptions.Center;
                TextMeshProUGUI name = UiFactory.Label(cell, month.Month.ToUpperInvariant(), TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
                name.alignment = TextAlignmentOptions.Center;
                TextMeshProUGUI sessions = UiFactory.Label(cell, month.Sessions, TextSize.Note, Theme.FadedInk);
                sessions.alignment = TextAlignmentOptions.Center;
            }

            return strip;
        }

        /// <summary>
        /// La nota de una persona, de 1 a 5 estrellas (idea 76, como Doctoralia), con la frase que la dice
        /// al lado: las estrellas nunca van solas.
        /// </summary>
        public static RectTransform Stars(Transform parent, int stars, string words)
        {
            RectTransform line = Line(parent, "Estrellas");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 4;
            for (int i = 1; i <= 5; i++)
            {
                Icons.Place(line, i <= stars ? "vitrina.estrella" : "vitrina.estrella.vacia", StarSize, i <= stars ? Theme.YoursInk : Theme.FadedInk);
            }

            TextMeshProUGUI label = UiFactory.Label(line, "  " + words, TextSize.Note, Theme.MutedInk);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return line;
        }
    }
}
