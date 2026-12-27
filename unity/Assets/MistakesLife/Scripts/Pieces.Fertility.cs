#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>Piezas de "Tu embarazo" (D8-5c): los nueve meses en una cuadrícula.</summary>
    public static partial class Pieces
    {
        /// <summary>Cuántos meses van por fila.</summary>
        private const int MonthsPerRow = 3;

        /// <summary>Alto de la casilla de un mes y lado de su dibujo.</summary>
        private const int PregnancyCellHeight = 190;

        private const float PregnancyIcon = 60f;

        /// <summary>Baja la página hasta la etiqueta con ese texto (para las capturas de lo que queda más abajo).</summary>
        public static void ScrollToText(RectTransform body, string text)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            ScrollRect? scroll = body.GetComponentInParent<ScrollRect>();
            TMP_Text? label = System.Array.Find(body.GetComponentsInChildren<TMP_Text>(), t => string.Equals(t.text, text, System.StringComparison.OrdinalIgnoreCase));
            if (scroll == null || scroll.viewport == null || label == null)
            {
                return;
            }

            scroll.StopMovement();
            float top = -body.InverseTransformPoint(label.rectTransform.position).y - label.rectTransform.rect.height;
            float room = Mathf.Max(0f, body.rect.height - scroll.viewport.rect.height);
            body.anchoredPosition = new Vector2(body.anchoredPosition.x, Mathf.Clamp(top - 40f, 0f, room));
        }

        /// <summary>
        /// Los nueve meses del embarazo, de a tres por fila: cada casilla con su dibujo, el mes y lo que toca. Lo
        /// que ya pasó lleva ✓, el mes de hoy ● y borde amarillo, y lo que falta va apagado con ○ (nunca solo color).
        /// </summary>
        public static RectTransform PregnancyMonths(Transform parent, IReadOnlyList<(string Icon, string Title, string Word, bool Done, bool Now)> months)
        {
            RectTransform grid = Stack(parent, "Meses del embarazo", 10);
            RectTransform row = grid;
            for (int i = 0; i < months.Count; i++)
            {
                if (i % MonthsPerRow == 0)
                {
                    row = Line(grid, "Tres meses");
                    HorizontalLayoutGroup line = row.GetComponent<HorizontalLayoutGroup>();
                    line.spacing = 10;
                    line.childForceExpandWidth = true;
                }

                (string icon, string title, string word, bool done, bool now) = months[i];
                RectTransform cell = Stack(row, "Mes", 6);
                VerticalLayoutGroup column = cell.GetComponent<VerticalLayoutGroup>();
                column.padding = new RectOffset(8, 8, 16, 14);
                column.childAlignment = TextAnchor.UpperCenter;
                column.childForceExpandWidth = false;
                LayoutElement size = cell.gameObject.AddComponent<LayoutElement>();
                size.minWidth = 0;
                size.preferredWidth = 1;
                size.flexibleWidth = 1;
                size.minHeight = PregnancyCellHeight;
                Image back = cell.gameObject.AddComponent<Image>();
                back.sprite = now ? Frame : Straight;
                back.type = Image.Type.Sliced;
                back.color = now ? Theme.YoursInk : Theme.Card;
                back.raycastTarget = false;

                EmojiIcon(cell, icon, PregnancyIcon);
                Color ink = now ? Theme.YoursInk : done ? Theme.Ink : Theme.FadedInk;
                TextMeshProUGUI name = UiFactory.Label(cell, (done ? "✓ " : now ? "● " : "○ ") + title, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
                name.alignment = TextAlignmentOptions.Center;
                TextMeshProUGUI what = UiFactory.Label(cell, word, TextSize.Note, done || now ? Theme.Ink : Theme.FadedInk);
                what.alignment = TextAlignmentOptions.Center;
            }

            return grid;
        }
    }
}
