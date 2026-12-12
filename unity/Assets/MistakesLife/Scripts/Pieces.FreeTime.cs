#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas del tiempo libre (12-12-2026, Isaias eligió el reloj de la tarde y el rosa de la
    /// tarde). Un solo idioma para todo el juego: el reloj rosa con su número. Va en la cabecera,
    /// en el costo de cada cosa que haces y en las respuestas de las cartas, para que el jugador lo
    /// reconozca sin leer. El color nunca va solo: siempre el reloj y el número.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>
        /// La ficha del tiempo libre: el reloj y un texto corto ("3", "−1", "+2 al mes"). Llena de
        /// rosa para lo que cuesta o lo que tienes; suave (fondo apenas rosa, letra rosa) para lo
        /// que devuelve o para lo que todavía no gastas.
        /// </summary>
        public static RectTransform FreeTimeChip(Transform parent, string text, bool filled = true, int size = TextSize.Note)
        {
            RectTransform chip = UiFactory.Child(parent, "Tiempo libre " + text);
            UiFactory.RoundedImage(chip.gameObject, filled ? Theme.FreeTime : Theme.FreeTimeSoft).raycastTarget = false;
            HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            int side = Mathf.RoundToInt(size * 0.45f);
            layout.padding = new RectOffset(side, side + 4, Mathf.RoundToInt(size * 0.18f), Mathf.RoundToInt(size * 0.18f));
            layout.spacing = Mathf.RoundToInt(size * 0.22f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Color ink = filled ? Theme.FreeTimeOnChip : Theme.FreeTime;
            Icons.Place(chip, Icons.FreeTime, size * 1.05f, ink);
            TextMeshProUGUI label = UiFactory.Label(chip, text, size, ink, FontStyles.Bold, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement fit = chip.gameObject.AddComponent<LayoutElement>();
            fit.flexibleWidth = 0;
            return chip;
        }

        /// <summary>
        /// Le pone a un botón (de <see cref="Button"/>) lo que gasta en tiempo libre: la ficha rosa
        /// con el reloj, a la derecha de su texto. Así toda petición que gasta tiempo lo muestra.
        /// </summary>
        public static UnityEngine.UI.Button WithFreeTime(UnityEngine.UI.Button button, int cost)
        {
            if (cost <= 0)
            {
                return button;
            }

            HorizontalLayoutGroup layout = button.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI? label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null && label.GetComponent<LayoutElement>() == null)
            {
                label.alignment = TextAlignmentOptions.Left;
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            FreeTimeChip(button.transform, cost.ToString(), filled: true);
            return button;
        }

        /// <summary>La ficha del tiempo libre sola en su línea, pegada a la izquierda (dentro de una columna).</summary>
        public static RectTransform FreeTimeChipLine(Transform parent, string text, bool filled = true)
        {
            RectTransform line = Line(parent, "Costo en tiempo libre");
            FreeTimeChip(line, text, filled);
            return line;
        }

        /// <summary>
        /// Los relojes del mes, uno por cada tiempo libre: rosas los que te quedan, apagados los que
        /// ya usaste. Se cuentan con la vista, como fichas sobre la mesa.
        /// </summary>
        public static RectTransform FreeTimeClocks(Transform parent, int left, int total, float size)
        {
            RectTransform row = Line(parent, "Relojes del mes");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = Mathf.RoundToInt(size * 0.22f);
            for (int i = 0; i < total; i++)
            {
                Image clock = Icons.Place(row, Icons.FreeTime, size, i < left ? Theme.FreeTime : Theme.FreeTimeUsed);
                clock.gameObject.name = i < left ? "Te queda" : "Usado";
            }

            return row;
        }

        /// <summary>
        /// Tu mes repartido (la "barra de tu mes"): un tramo por cada cosa que se lleva tiempo,
        /// ancho según cuánto se lleva, con su dibujo y su número; al final, en rosa con el reloj, lo
        /// que queda para ti. Debajo, la base: "16 ratos en un mes sin nada encima".
        /// </summary>
        public static RectTransform FreeTimeMonthBar(Transform parent, IReadOnlyList<(string Icon, int Amount)> taken, int yours, string under)
        {
            RectTransform column = Stack(parent, "Tu mes repartido", 12);
            RectTransform bar = Line(column, "Barra");
            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;
            bar.gameObject.AddComponent<LayoutElement>().minHeight = 112;
            foreach ((string icon, int amount) in taken)
            {
                if (amount <= 0)
                {
                    continue;
                }

                RectTransform piece = UiFactory.Child(bar, "Se lleva " + icon);
                UiFactory.RoundedImage(piece.gameObject, Theme.FreeTimeTaken).raycastTarget = false;
                LayoutElement width = piece.gameObject.AddComponent<LayoutElement>();
                // El ancho sale solo de cuánto se lleva (flexible): lo que mide el número adentro no
                // empuja la barra fuera de la pantalla.
                width.flexibleWidth = amount;
                width.minWidth = width.preferredWidth = 56;
                VerticalLayoutGroup inside = piece.gameObject.AddComponent<VerticalLayoutGroup>();
                inside.childAlignment = TextAnchor.MiddleCenter;
                inside.childControlWidth = false;
                inside.childControlHeight = false;
                inside.spacing = 2;
                RawImage emoji = EmojiIcon(piece, icon, 40);
                emoji.GetComponent<LayoutElement>().ignoreLayout = false;
                TextMeshProUGUI number = UiFactory.Label(piece, amount.ToString(), TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
                number.alignment = TextAlignmentOptions.Center;
                number.rectTransform.sizeDelta = new Vector2(56, 40);
            }

            if (yours > 0)
            {
                RectTransform mine = UiFactory.Child(bar, "Para ti");
                UiFactory.RoundedImage(mine.gameObject, Theme.FreeTime).raycastTarget = false;
                LayoutElement width = mine.gameObject.AddComponent<LayoutElement>();
                width.flexibleWidth = yours;
                width.minWidth = width.preferredWidth = 80;
                VerticalLayoutGroup inside = mine.gameObject.AddComponent<VerticalLayoutGroup>();
                inside.childAlignment = TextAnchor.MiddleCenter;
                inside.childControlWidth = false;
                inside.childControlHeight = false;
                inside.spacing = 2;
                Icons.Place(mine, Icons.FreeTime, 44, Theme.FreeTimeOnChip);
                TextMeshProUGUI number = UiFactory.Label(mine, yours.ToString(), TextSize.Note, Theme.FreeTimeOnChip, FontStyles.Bold, Face.Mono);
                number.alignment = TextAlignmentOptions.Center;
                number.rectTransform.sizeDelta = new Vector2(80, 40);
            }

            UiFactory.Label(column, under, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            return column;
        }

        /// <summary>
        /// Una causa de tu tiempo: su dibujo en un cuadro, el nombre, la frase que explica y, a la
        /// derecha, cuánto se lleva ("−8", en tinta) o cuánto devuelve ("+2" con el reloj rosa).
        /// </summary>
        public static RectTransform FreeTimeCause(Transform parent, string icon, string label, string detail, int amount, string amountLabel, UnityAction? onClick = null)
        {
            RectTransform row = Stack(parent, "Causa " + label, 0);
            Rule(row);
            RectTransform line = Line(row, "Causa");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 22, 22);
            IconTile(line, icon.Length > 0 ? icon : "•", 88, amount > 0 ? Theme.FreeTimeSoft : Theme.Card);
            RectTransform words = Stack(line, "Palabras", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, label, TextSize.Body, Theme.Ink, FontStyles.Bold);
            if (detail.Length > 0)
            {
                UiFactory.Label(words, detail, TextSize.Note, Theme.MutedInk);
            }

            if (amount > 0)
            {
                FreeTimeChip(line, amountLabel, filled: false);
            }
            else
            {
                TextMeshProUGUI value = UiFactory.Label(line, amountLabel, TextSize.Title, Theme.MutedInk, FontStyles.Bold, Face.Mono);
                KeepWhole(value);
            }

            if (onClick != null)
            {
                Image touch = row.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }

            return row;
        }
    }
}
