#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>Las piezas de "Tu mesa" (Tu dinero con vida): las etiquetas de la mesa, tu mes, la propuesta y la foto de tu meta.</summary>
    public static partial class Pieces
    {
        /// <summary>
        /// El nombre y el dato de una cosa de la mesa, en una etiqueta clara puesta sobre la foto. Toda la cosa se toca,
        /// no solo la etiqueta. <paramref name="area"/> es dónde está en la foto, de 0 a 1.
        /// </summary>
        public static RectTransform TableTag(RectTransform photo, Rect area, MoneyThingView thing, UnityAction onClick)
        {
            TouchArea(photo, area.min, area.max, onClick);

            RectTransform tag = UiFactory.Column(photo, thing.Label, 0, 0);
            VerticalLayoutGroup layout = tag.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 14, 14);
            layout.childForceExpandWidth = false;
            Image back = Soft(tag.gameObject, Theme.Card, 34f);
            OneLine(UiFactory.Label(tag, thing.Label, TextSize.Note, Theme.MutedInk));
            OneLine(UiFactory.Label(tag, thing.Value, TextSize.Emphasis, thing.Bad ? Theme.Bad : Theme.Ink, FontStyles.Bold));
            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tag.anchorMin = tag.anchorMax = new Vector2(Mathf.Clamp(area.center.x, 0.22f, 0.78f), Mathf.Max(area.yMin, 0.115f));
            tag.pivot = new Vector2(0.5f, 0.6f);
            tag.anchoredPosition = Vector2.zero;
            Touch(tag, back, onClick);
            return tag;
        }

        /// <summary>Una pastilla clara sobre la foto con un monto grande (lo que tienes). Devuelve el monto, para que suba contando.</summary>
        public static TextMeshProUGUI AmountPill(Transform parent, string amount, bool bad, UnityAction onClick)
        {
            RectTransform pill = UiFactory.Child(parent, "Lo que tienes");
            HorizontalLayoutGroup inside = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            inside.padding = new RectOffset(40, 40, 0, 0);
            inside.childAlignment = TextAnchor.MiddleCenter;
            inside.childControlWidth = true;
            inside.childControlHeight = true;
            inside.childForceExpandWidth = false;
            inside.childForceExpandHeight = false;
            LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 112f;
            Image back = Soft(pill.gameObject, Theme.Card, 56f);
            TextMeshProUGUI label = UiFactory.Label(pill, amount, TextSize.Subtitle, bad ? Theme.Bad : Theme.Ink, FontStyles.Bold);
            KeepWhole(label);
            Touch(pill, back, onClick);
            return label;
        }

        /// <summary>Tu mes: la frase grande, la barra de lo que se va y de cuánto. Devuelve el relleno de la barra, o null si no hay barra.</summary>
        public static RectTransform? MonthCard(Transform parent, MoneyMonthView month)
        {
            RectTransform card = SoftCard(parent, "Tu mes", 18);
            FitOneLine(UiFactory.Label(card, month.Title, TextSize.Title, month.Short ? Theme.Bad : month.GoneShare < 0 ? Theme.Ink : Theme.Good, FontStyles.Bold), TextSize.Title);
            RectTransform? fill = null;
            if (month.GoneShare >= 0)
            {
                RectTransform bar = SoftMeter(card, (float)month.GoneShare, month.Short ? Theme.Bad : Theme.MutedInk, month.Short ? Theme.BarBack : Theme.Good, null);
                fill = (RectTransform)bar.Find("Relleno");
            }

            UiFactory.Label(card, month.Note, TextSize.Body, Theme.MutedInk);
            return fill;
        }

        /// <summary>La única propuesta del mes: de qué se trata, su detalle con lo que cuesta y el botón que la resuelve.</summary>
        public static RectTransform ProposalCard(Transform parent, string kicker, string emoji, MoneyProposalView proposal, UnityAction onClick)
        {
            RectTransform card = SoftCard(parent, "Propuesta", 14);
            UiFactory.Label(card, kicker, TextSize.Note, Theme.MutedInk, FontStyles.Bold);
            UiFactory.Label(card, proposal.Title, TextSize.Subtitle, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(card, proposal.Detail, TextSize.Body, Theme.MutedInk);
            EmojiButton(card, emoji, proposal.Door.Label, true, onClick);
            return card;
        }

        /// <summary>Una acción con su dibujo y su texto: nunca solo texto (regla de Isaias del 27-12-2026). Amarilla la principal.</summary>
        public static RectTransform EmojiButton(Transform parent, string emoji, string text, bool main, UnityAction onClick)
        {
            RectTransform button = Line(parent, text);
            HorizontalLayoutGroup layout = button.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 20, 20);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleCenter;
            button.gameObject.AddComponent<LayoutElement>().minHeight = 140f;
            Image back = Soft(button.gameObject, main ? Theme.Accent : Theme.Option, 40f);
            EmojiIcon(button, emoji, 72f);
            UiFactory.Label(button, text, TextSize.Emphasis, main ? Theme.AccentText : Theme.Ink, FontStyles.Bold);
            Touch(button, back, onClick);
            return button;
        }

        /// <summary>Un verbo en un cuadro, con su dibujo arriba: van tres en una fila.</summary>
        public static RectTransform VerbTile(Transform parent, string emoji, string verb, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, verb, 0, 10);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 24, 22);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            LayoutElement width = tile.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Image back = Soft(tile.gameObject, Theme.Card, 40f);
            EmojiIcon(tile, emoji, 72f);
            UiFactory.Label(tile, verb, TextSize.Body, Theme.Ink, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            Touch(tile, back, onClick);
            return tile;
        }

        /// <summary>
        /// Algo que puedes hacer, en una fila con su línea. La primera va en amarillo; si está cerrada, lleva el candado y
        /// lo que pide, y no se toca.
        /// </summary>
        public static RectTransform MoneyRow(Transform parent, string emoji, string verb, string note, bool main, bool locked, UnityAction onClick)
        {
            RectTransform row = Line(parent, verb);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(34, 34, 24, 26);
            layout.spacing = 30;
            Image back = Soft(row.gameObject, main ? Theme.Accent : locked ? Theme.Option : Theme.Card, 44f);
            Color ink = main ? Theme.AccentText : locked ? Theme.MutedInk : Theme.Ink;
            if (locked)
            {
                Icons.Place(row, Icons.Lock, 72f, ink);
            }
            else
            {
                EmojiIcon(row, emoji, 80f);
            }

            RectTransform text = Stack(row, "Texto", 4);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, verb, TextSize.Emphasis, ink, FontStyles.Bold);
            if (note.Length > 0)
            {
                UiFactory.Label(text, note, TextSize.Note, main ? Theme.AccentText : Theme.MutedInk);
            }

            if (locked)
            {
                back.raycastTarget = false;
                return row;
            }

            KeepWhole(UiFactory.Label(row, "›", TextSize.Title, ink, FontStyles.Bold));
            Touch(row, back, onClick);
            return row;
        }

        /// <summary>Una fila para poner cuadros iguales uno al lado del otro.</summary>
        public static RectTransform TileRow(Transform parent)
        {
            RectTransform line = Line(parent, "Tres cosas para hacer");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childForceExpandHeight = true;
            return line;
        }

        /// <summary>Una línea con su monto a la derecha y, si hace falta, una nota debajo del nombre.</summary>
        public static RectTransform AmountLine(Transform parent, string label, string amount, string note, Color ink)
        {
            RectTransform line = Line(parent, label);
            RectTransform text = Stack(line, "Qué es", 2);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, label, TextSize.Body, Theme.Ink, FontStyles.Bold);
            if (note.Length > 0)
            {
                UiFactory.Label(text, note, TextSize.Note, Theme.MutedInk);
            }

            KeepWhole(UiFactory.Label(line, amount, TextSize.Emphasis, ink, FontStyles.Bold));
            return line;
        }

        /// <summary>La cabecera de una ventanita: el título y, a la derecha, la X para cerrarla.</summary>
        public static void SheetTop(Transform parent, string title, string? line, UnityAction onClose)
        {
            RectTransform head = Line(parent, "Cabecera");
            RectTransform text = Stack(head, "Título", 4);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, title, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            if (!string.IsNullOrEmpty(line))
            {
                UiFactory.Label(text, line!, TextSize.Body, Theme.MutedInk);
            }

            RoundButton(head, "×", "Cerrar", Theme.Option, onClose);
        }

        /// <summary>
        /// La carta al centro para elegir, con el fondo bloqueado: como toda decisión del juego. Se desliza por dentro si es
        /// larga. Devuelve la capa entera; el contenido va en <paramref name="body"/>.
        /// </summary>
        public static RectTransform CenterCard(Transform parent, string name, UnityAction onClose, out RectTransform body)
        {
            RectTransform layer = HalfSheet(parent, name, onClose, out body);
            layer.GetComponent<Image>().color = Theme.MomentShade;
            RectTransform box = (RectTransform)layer.Find("Ventanita");
            box.anchorMin = new Vector2(0f, 0.5f);
            box.anchorMax = new Vector2(1f, 0.5f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(-72f, 0f);
            box.anchoredPosition = Vector2.zero;
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 44);
            box.Find("Rayita").gameObject.SetActive(false);
            return layer;
        }

        /// <summary>
        /// Una opción de un gasto: su nombre, su precio, lo que ganas (✓) y lo que pierdes (▲). La de hoy lo dice con una
        /// ficha; la elegida lleva borde y su marca, además del color.
        /// </summary>
        public static RectTransform SpendOption(Transform parent, BudgetOptionView option, string? tag, bool chosen, UnityAction? onClick)
        {
            RectTransform card = UiFactory.Column(parent, option.Label, 28, 14);
            Image back = Soft(card.gameObject, chosen ? Theme.Accent : Theme.Option, 40f);
            Color ink = chosen ? Theme.AccentText : Theme.Ink;
            RectTransform head = Line(card, "Nombre y precio");
            TextMeshProUGUI name = UiFactory.Label(head, (chosen ? "✓ " : string.Empty) + option.Label + (tag == null ? string.Empty : " · " + tag), TextSize.Emphasis, ink, FontStyles.Bold);
            LayoutElement size = name.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            KeepWhole(UiFactory.Label(head, option.PriceLabel, TextSize.Emphasis, ink, FontStyles.Bold));
            foreach (string gain in option.Gains)
            {
                SignLine(card, "✓", gain, chosen ? ink : Theme.Good, ink);
            }

            foreach (string loss in option.Losses)
            {
                SignLine(card, "▲", loss, chosen ? ink : Theme.Bad, ink);
            }

            Touch(card, back, onClick);
            return card;
        }

        private static void SignLine(Transform parent, string sign, string text, Color signInk, Color ink)
        {
            RectTransform line = Line(parent, text);
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.UpperLeft;
            KeepWhole(UiFactory.Label(line, sign, TextSize.Body, signInk, FontStyles.Bold));
            LayoutElement size = UiFactory.Label(line, text, TextSize.Body, ink).gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
        }

        private const float GoalPhotoHeight = 360f;

        /// <summary>
        /// Tu meta tiene foto (idea 5): empieza en blanco y negro y el color sube desde abajo con lo que llevas guardado;
        /// el porcentaje va escrito, para no depender del color. Devuelve la parte a color, para que suba al entrar.
        /// </summary>
        public static RectTransform GoalPhoto(Transform parent, SavingsGoalView goal)
        {
            RectTransform card = UiFactory.Column(parent, "Meta " + goal.Name, 30, 12);
            Soft(card.gameObject, Theme.Option, 44f).raycastTarget = false;
            RectTransform frame = UiFactory.Child(card, "Foto de la meta");
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = GoalPhotoHeight;
            Texture2D? picture = Resources.Load<Texture2D>("Banco/" + GoalPictureName(goal.KindId));
            RectTransform gray = Centered(frame, "En blanco y negro", picture, GoalPhotoHeight);
            gray.GetComponent<RawImage>().material = PastMaterial;

            RectTransform color = UiFactory.Child(frame, "A color");
            UiFactory.Stretch(color);
            color.anchorMax = new Vector2(1f, Mathf.Clamp01(goal.Percent / 100f));
            color.gameObject.AddComponent<RectMask2D>();
            RectTransform inside = Centered(color, "Foto", picture, GoalPhotoHeight);
            inside.anchorMin = inside.anchorMax = new Vector2(0.5f, 0f);
            inside.pivot = new Vector2(0.5f, 0f);

            RectTransform words = Line(card, "Cuánto lleva");
            TextMeshProUGUI name = UiFactory.Label(words, goal.Name, TextSize.Subtitle, Theme.Ink, FontStyles.Bold);
            LayoutElement wide = name.gameObject.AddComponent<LayoutElement>();
            wide.minWidth = 0f;
            wide.flexibleWidth = 1f;
            if (goal.Percent >= 0)
            {
                KeepWhole(UiFactory.Label(words, goal.Percent + " %", TextSize.Title, Theme.Good, FontStyles.Bold));
            }

            UiFactory.Label(card, goal.TargetLabel.Length > 0 ? goal.BalanceLabel + " · " + goal.TargetLabel : goal.BalanceLabel, TextSize.Body, Theme.Ink);
            return color;
        }

        private static string GoalPictureName(string goalId) => goalId == "meta.pie_casa" ? "casa" : goalId == "meta.viaje" ? "maleta" : "alcancia";

        private static RectTransform Centered(Transform parent, string name, Texture? picture, float height)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.texture = picture;
            image.color = picture == null ? Color.clear : Color.white;
            image.raycastTarget = false;
            float shape = picture == null ? 1f : (float)picture.width / picture.height;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(height * shape, height);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }
    }
}
