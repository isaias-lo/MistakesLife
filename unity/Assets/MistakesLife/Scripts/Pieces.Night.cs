#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de la noche (D8-E2c, bocetos aprobados por Isaias el 10-12-2026): lo que hicieron
    /// con tu celular como avisos con el logo de cada app, el comprobante que te manda tu mamá y la
    /// ficha de cada escudo.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Lado del logo de cada línea de lo que hicieron con tu celular.</summary>
        private const int TimelineLogo = 72;

        /// <summary>Lado del dibujo de un escudo.</summary>
        private const int ShieldIcon = 72;

        /// <summary>
        /// Lo que hicieron con tu celular (pantalla E e idea 54, los avisos de la pantalla bloqueada):
        /// un papel del banco con su título, cuándo ("En minutos") y una línea por cada cosa, con el
        /// logo de la app donde pasó (tu banco, Mercado, Mensajito), qué fue, el detalle y el monto en
        /// rojo con su signo. Abajo el total. Devuelve el papel, para ponerle su timbre.
        /// </summary>
        public static RectTransform AppTimeline(Transform parent, string title, string when,
            IReadOnlyList<(string LogoId, string Title, string Detail, string Amount)> lines, string totalLabel, string total)
        {
            RectTransform card = UiFactory.Column(parent, "Lo que hicieron", 32, 14, Theme.Paper);
            UiFactory.Label(card, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            if (when.Length > 0)
            {
                UiFactory.Label(card, when, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            }

            foreach ((string logo, string what, string detail, string amount) in lines)
            {
                RuleOf(card, Theme.PaperRule, 2);
                RectTransform line = Line(card, "Aviso");
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                AppLogo(line, logo, TimelineLogo);
                RectTransform words = Stack(line, "Qué pasó", 4);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, what, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
                if (detail.Length > 0)
                {
                    UiFactory.Label(words, detail, TextSize.Note, Theme.PaperMutedInk);
                }

                if (amount.Length > 0)
                {
                    TextMeshProUGUI value = UiFactory.Label(line, amount, TextSize.Body, Theme.KeyInk, FontStyles.Bold, Face.Mono);
                    value.alignment = TextAlignmentOptions.Right;
                    KeepWhole(value);
                }
            }

            if (total.Length > 0)
            {
                RuleOf(card, Theme.PaperInk, 2);
                PaperLine(card, totalLabel, total, Theme.KeyInk, FontStyles.Bold);
            }

            return card;
        }

        /// <summary>
        /// El comprobante de una transferencia que llega como foto en un chat (idea 56): papelito con
        /// su título chico, el monto grande en letra de máquina y a quién fue.
        /// </summary>
        public static RectTransform TransferSlip(Transform parent, string title, string amount, string detail)
        {
            RectTransform slip = UiFactory.Column(parent, "Comprobante", 20, 6, Theme.Paper);
            UiFactory.Label(slip, title, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            TextMeshProUGUI big = UiFactory.Label(slip, amount, TextSize.Subtitle, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            big.textWrappingMode = TextWrappingModes.NoWrap;
            if (detail.Length > 0)
            {
                UiFactory.Label(slip, detail, TextSize.Note, Theme.PaperMutedInk);
            }

            return slip;
        }

        /// <summary>
        /// Un escudo contra el robo (pantalla G): su dibujo, su nombre, el precio al mes, lo que hace
        /// y si lo tienes, con ✓ o × y la palabra (el color nunca va solo).
        /// </summary>
        public static RectTransform ShieldCard(Transform parent, string icon, string name, string price, string perMonth, string detail,
            bool active, string activeLabel)
        {
            RectTransform card = UiFactory.Column(parent, "Escudo", 28, 10, Theme.Paper);
            RectTransform head = Line(card, "Nombre y precio");
            if (icon.Length > 0)
            {
                EmojiIcon(head, icon, ShieldIcon);
            }

            TextMeshProUGUI title = UiFactory.Label(head, name, TextSize.Emphasis, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string cost = perMonth.Length > 0 ? price + " " + perMonth : price;
            TextMeshProUGUI value = UiFactory.Label(head, cost, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            value.alignment = TextAlignmentOptions.Right;
            KeepWhole(value);

            UiFactory.Label(card, detail, TextSize.Note, Theme.PaperMutedInk);
            UiFactory.Label(card, (active ? "✓ " : "× ") + activeLabel, TextSize.Note, active ? Theme.GoodPaperInk : Theme.BadPaperInk,
                FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            return card;
        }

        /// <summary>Alto de la barra más alta de Tus noches.</summary>
        private const int NightBarHeight = 220;

        /// <summary>Lado del dibujo de lo que te dejó una noche.</summary>
        private const int NightMemoryIcon = 56;

        /// <summary>
        /// Las noches de cada mes en barras (Tus noches, D8-E2c-3): una columna por mes con su número
        /// arriba y su inicial abajo. Las barras van en amarillo (lo tuyo); la del mes con más noches
        /// en rojo y con ▲ sobre el número, para que no dependa solo del color.
        /// </summary>
        public static RectTransform MonthBars(Transform parent, IReadOnlyList<(string Label, int Value, bool Most)> months)
        {
            RectTransform row = Line(parent, "Barras por mes");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.LowerCenter;
            int max = 1;
            foreach ((string _, int value, bool _) in months)
            {
                max = Mathf.Max(max, value);
            }

            foreach ((string label, int value, bool most) in months)
            {
                RectTransform column = Stack(row, "Mes " + label, 8);
                column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
                column.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI number = UiFactory.Label(column, most ? "▲ " + value : value.ToString(), TextSize.Note,
                    most ? Theme.Bad : Theme.Ink, FontStyles.Bold, Face.Mono);
                number.alignment = TextAlignmentOptions.Center;

                RectTransform bar = UiFactory.Child(column, "Barra");
                Image fill = bar.gameObject.AddComponent<Image>();
                fill.sprite = Straight;
                fill.type = Image.Type.Sliced;
                fill.color = most ? Theme.Bad : Theme.Accent;
                fill.raycastTarget = false;
                LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
                size.preferredHeight = value == 0 ? 4 : Mathf.Max(12, NightBarHeight * value / max);
                size.flexibleWidth = 1;

                TextMeshProUGUI month = UiFactory.Label(column, label, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                month.alignment = TextAlignmentOptions.Center;
            }

            return row;
        }

        /// <summary>
        /// Lo que te dejó una noche (Tus noches): su dibujo, lo que anotaste en tu diario, el mes y
        /// una marca ▲ si fue malo o ✓ si salió bien (con su color, nunca solo el color).
        /// </summary>
        public static RectTransform NightMemory(Transform parent, string icon, string text, string when, bool bad)
        {
            RectTransform line = Line(parent, "Lo que te dejó una noche");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childAlignment = TextAnchor.MiddleLeft;
            if (icon.Length > 0)
            {
                EmojiIcon(line, icon, NightMemoryIcon);
            }

            RectTransform words = Stack(line, "Texto", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, text, TextSize.Body, Theme.Ink);
            UiFactory.Label(words, when, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            TextMeshProUGUI mark = UiFactory.Label(line, bad ? "▲" : "✓", TextSize.Emphasis, bad ? Theme.Bad : Theme.Good, FontStyles.Bold, Face.Mono);
            KeepWhole(mark);
            return line;
        }

        /// <summary>
        /// Lo que dijo alguien con su cara (tu médica en Tus noches): su foto carnet, quién lo dijo
        /// arriba con ▲ en letra de máquina, la frase y abajo su nombre y el mes.
        /// </summary>
        public static RectTransform SaidBy(Transform parent, Texture? face, string kicker, string quote, string who)
        {
            RectTransform line = Line(parent, "Lo que dijo");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.UpperLeft;
            Carnet(line, face, 120);
            RectTransform words = Stack(line, "Texto", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            // La ▲ va en letra de máquina: la letra del texto no la tiene.
            UiFactory.Label(words, "▲ " + kicker, TextSize.Note, Theme.Bad, FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(words, quote, TextSize.Body, Theme.Ink, FontStyles.Italic);
            UiFactory.Label(words, who, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            return line;
        }
    }
}
