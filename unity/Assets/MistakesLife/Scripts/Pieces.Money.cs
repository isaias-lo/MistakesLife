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
            OneLine(UiFactory.Label(tag, thing.Label, TextSize.Body, Theme.MutedInk));
            Color ink = thing.Bad ? Theme.Bad : thing.Id == MoneyThingView.Bills ? Theme.Good : Theme.Ink;
            RectTransform value = Line(tag, thing.Value);
            value.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            OneLine(UiFactory.Label(value, thing.Value, TextSize.Emphasis, ink, FontStyles.Normal, Face.Title));
            if (thing.Id == MoneyThingView.Bills && !thing.Bad)
            {
                Icons.Place(value, "mitubo.listo", 44f, ink);
            }

            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tag.anchorMin = tag.anchorMax = new Vector2(Mathf.Clamp(area.center.x, 0.22f, 0.78f), Mathf.Max(area.yMin, 0.115f));
            tag.pivot = new Vector2(0.5f, 0.6f);
            tag.anchoredPosition = Vector2.zero;
            Touch(tag, back, onClick);
            return tag;
        }

        /// <summary>Una pastilla clara sobre la foto, con la letra gruesa: "‹ Tu dinero" a un lado y lo que tienes al otro.</summary>
        public static TextMeshProUGUI TablePill(Transform parent, string text, int size, Color ink, bool back, UnityAction onClick)
        {
            RectTransform pill = Line(parent, back ? "Volver" : "Lo que tienes");
            HorizontalLayoutGroup inside = pill.GetComponent<HorizontalLayoutGroup>();
            inside.padding = new RectOffset(back ? 34 : 46, 46, 0, 0);
            inside.spacing = 20;
            LayoutElement high = pill.gameObject.AddComponent<LayoutElement>();
            high.minHeight = high.preferredHeight = 140f;
            Image shape = Soft(pill.gameObject, Theme.Card, 70f);
            if (back)
            {
                Icons.Place(pill, "mesa.volver", 58f, ink);
            }

            TextMeshProUGUI label = UiFactory.Label(pill, text, size, ink, FontStyles.Normal, Face.Title);
            KeepWhole(label);
            Touch(pill, shape, onClick);
            return label;
        }

        /// <summary>Tu mes: lo que te queda en grande, la barra de lo que se va y de cuánto. Devuelve el relleno de la barra.</summary>
        public static RectTransform MonthCard(Transform parent, MoneyMonthView month)
        {
            RectTransform card = SoftCard(parent, "Tu mes", 20);
            Split(card, month.Label, TextSize.Emphasis, Theme.MutedInk, out RectTransform top);
            KeepWhole(UiFactory.Label(top, month.Amount, TextSize.ScreenTitle, month.Short ? Theme.Bad : Theme.Good, FontStyles.Normal, Face.Title));
            RectTransform bar = SoftMeter(card, (float)month.GoneShare, month.Short ? Theme.Bad : Theme.MutedInk, month.Short ? Theme.BarBack : Theme.Good, null);
            Split(card, month.GoneLabel, TextSize.Body, Theme.Ink, out RectTransform foot);
            KeepWhole(UiFactory.Label(foot, month.IncomeLabel, TextSize.Body, Theme.MutedInk));
            RectTransform gone = (RectTransform)bar.Find("Relleno");

            // Una rendija entre lo que se va y lo que queda, para que se distingan sin depender del color.
            RectTransform gap = UiFactory.Child(gone, "Rendija");
            gap.anchorMin = new Vector2(1f, 0f);
            gap.anchorMax = Vector2.one;
            gap.sizeDelta = new Vector2(8f, 0f);
            Image cut = gap.gameObject.AddComponent<Image>();
            cut.color = Theme.Card;
            cut.raycastTarget = false;
            return gone;
        }

        /// <summary>Una fila con un texto que ocupa lo que sobra a la izquierda; a la derecha va lo que se agregue.</summary>
        private static void Split(Transform parent, string left, int size, Color ink, out RectTransform line)
        {
            line = Line(parent, left);
            LayoutElement wide = UiFactory.Label(line, left, size, ink).gameObject.AddComponent<LayoutElement>();
            wide.minWidth = 0f;
            wide.flexibleWidth = 1f;
        }

        /// <summary>La única propuesta del mes, en una línea con su botón al lado: así queda todo a la vista.</summary>
        public static RectTransform ProposalCard(Transform parent, string icon, string text, string button, UnityAction onClick)
        {
            RectTransform card = Line(parent, "Propuesta");
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(38, 30, 26, 26);
            layout.spacing = 26;
            Soft(card.gameObject, Theme.Card, 44f).raycastTarget = false;
            LayoutElement wide = UiFactory.Label(card, text, TextSize.Emphasis, Theme.Ink, FontStyles.Bold).gameObject.AddComponent<LayoutElement>();
            wide.minWidth = 0f;
            wide.flexibleWidth = 1f;
            RectTransform go = Line(card, button);
            HorizontalLayoutGroup inside = go.GetComponent<HorizontalLayoutGroup>();
            inside.padding = new RectOffset(32, 36, 0, 0);
            inside.spacing = 16;
            LayoutElement high = go.gameObject.AddComponent<LayoutElement>();
            high.minHeight = high.preferredHeight = 134f;
            Image shape = Soft(go.gameObject, Theme.Accent, 36f);
            Icons.Place(go, icon, 56f, Theme.AccentText);
            KeepWhole(UiFactory.Label(go, button, TextSize.Emphasis, Theme.AccentText, FontStyles.Normal, Face.Title));
            Touch(go, shape, onClick);
            return card;
        }

        /// <summary>Un mes difícil o sin sueldo: la frase grande y su línea, sin cuadro, para que manden las salidas de abajo.</summary>
        public static void TableHeadline(Transform parent, MoneyMonthView month)
        {
            RectTransform text = Stack(parent, "Tu mes", 6);
            UiFactory.Label(text, month.Title, TextSize.Title, month.Short ? Theme.Bad : Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(text, month.Note, TextSize.Emphasis, Theme.MutedInk);
        }

        /// <summary>Un cuadro con borde fino: el borde es un cuadro atrás y el relleno va un poco más adentro.</summary>
        private static Image Framed(RectTransform card, Color line, Color fill, float corner, float thick)
        {
            Image border = Soft(card.gameObject, line, corner);
            RectTransform inside = UiFactory.Child(card, "Relleno del cuadro");
            inside.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(thick, thick);
            inside.offsetMax = new Vector2(-thick, -thick);
            Soft(inside.gameObject, fill, corner - thick).raycastTarget = false;
            inside.SetAsFirstSibling();
            return border;
        }

        /// <summary>Una acción con su dibujo y su texto: nunca solo texto (regla de Isaias del 27-12-2026). Amarilla la principal.</summary>
        public static RectTransform IconButton(Transform parent, string icon, string text, bool main, UnityAction onClick)
        {
            RectTransform button = Line(parent, text);
            HorizontalLayoutGroup layout = button.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 20, 20);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleCenter;
            button.gameObject.AddComponent<LayoutElement>().minHeight = 140f;
            Image back = Soft(button.gameObject, main ? Theme.Accent : Theme.Option, 40f);
            Icons.Place(button, icon, 64f, main ? Theme.AccentText : Theme.Ink);
            UiFactory.Label(button, text, TextSize.Emphasis, main ? Theme.AccentText : Theme.Ink, FontStyles.Normal, Face.Title);
            Touch(button, back, onClick);
            return button;
        }

        /// <summary>Un verbo en un cuadro, con su dibujo arriba: van tres en una fila.</summary>
        public static RectTransform VerbTile(Transform parent, string icon, string verb, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, verb, 0, 10);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 24, 22);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            LayoutElement width = tile.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Image back = Framed(tile, Theme.Rule, Theme.Card, 40f, 4f);
            Icons.Place(tile, icon, 70f, Theme.TableIcon);
            UiFactory.Label(tile, verb, TextSize.Body, Theme.Ink, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            Touch(tile, back, onClick);
            return tile;
        }

        /// <summary>
        /// Algo que puedes hacer, en una fila con su dibujo y su línea. Si está cerrada, lleva el candado y lo que pide, y no
        /// se toca.
        /// </summary>
        public static RectTransform MoneyRow(Transform parent, string icon, string verb, string note, bool locked, UnityAction onClick)
        {
            RectTransform row = Line(parent, verb);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(38, 34, 26, 28);
            layout.spacing = 34;
            Image back = Framed(row, Theme.Rule, locked ? Theme.Background : Theme.Card, 40f, 4f);
            Icons.Place(row, locked ? Icons.Lock : icon, 74f, locked ? Theme.MutedInk : Theme.TableIcon);
            RectTransform text = Stack(row, "Texto", 2);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, verb, TextSize.Emphasis, locked ? Theme.MutedInk : Theme.Ink, FontStyles.Normal, Face.Title);
            if (note.Length > 0)
            {
                UiFactory.Label(text, note, TextSize.Body, Theme.MutedInk);
            }

            if (locked)
            {
                back.raycastTarget = false;
                return row;
            }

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
            box.GetComponentInChildren<SheetHeight>().Max = CenterCardMax;
            return layer;
        }

        /// <summary>
        /// Una opción de un gasto: su dibujo, su nombre, su precio y, en etiquetas, lo que ganas (✓ en verde) y lo que pierdes
        /// (▲ en rojo). La de hoy lo dice con una ficha; la elegida lleva el borde grueso y el fondo claro.
        /// </summary>
        public static RectTransform SpendOption(Transform parent, string emoji, BudgetOptionView option, string? tag, bool chosen, UnityAction? onClick)
        {
            RectTransform card = UiFactory.Column(parent, option.Label, 30, 14);
            Image back = Framed(card, chosen ? Theme.BarSelected : Theme.Rule, chosen ? Theme.Background : Theme.Card, 40f, chosen ? 9f : 4f);
            RectTransform head = Line(card, "Nombre y precio");
            head.GetComponent<HorizontalLayoutGroup>().spacing = 18;
            if (option.Id.StartsWith("servicio.transporte.", System.StringComparison.Ordinal))
            {
                Icons.Place(head, option.Id, 66f, Theme.TableIcon);
            }
            else if (emoji.Length > 0)
            {
                EmojiIcon(head, emoji, 60f);
            }

            TextMeshProUGUI name = UiFactory.Label(head, option.Label, TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            LayoutElement size = name.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            if (tag != null)
            {
                RectTransform today = Line(head, "Hoy");
                today.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 20, 6, 6);
                Soft(today.gameObject, Theme.Option, 22f).raycastTarget = false;
                KeepWhole(UiFactory.Label(today, tag, TextSize.Note, Theme.Ink, FontStyles.Bold));
            }

            KeepWhole(UiFactory.Label(head, option.PriceLabel, TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title));

            // Cada etiqueta mide lo que su texto; si no cabe, baja de línea en vez de cortarse.
            RectTransform chips = Stack(card, "Lo que cambia", 10);
            chips.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            foreach (string gain in option.Gains)
            {
                SignChip(chips, true, gain, Theme.MomentGain, Theme.MomentGainInk);
            }

            foreach (string loss in option.Losses)
            {
                SignChip(chips, false, loss, Theme.MomentLoss, Theme.MomentLossInk);
            }

            Touch(card, back, onClick);
            return card;
        }

        private static void SignChip(Transform parent, bool gain, string text, Color back, Color ink)
        {
            RectTransform chip = Line(parent, text);
            HorizontalLayoutGroup layout = chip.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 24, 8, 10);
            layout.spacing = 12;
            Soft(chip.gameObject, back, 26f).raycastTarget = false;
            if (gain)
            {
                Icons.Place(chip, "mitubo.listo", 42f, ink);
            }
            else
            {
                KeepWhole(UiFactory.Label(chip, "▲", TextSize.Body, ink, FontStyles.Bold));
            }

            UiFactory.Label(chip, text, TextSize.Body, ink, FontStyles.Bold);
        }

        /// <summary>Lo más alta que puede ser una carta al centro: cabe entera en el celular más corto.</summary>
        private const float CenterCardMax = 1640f;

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
