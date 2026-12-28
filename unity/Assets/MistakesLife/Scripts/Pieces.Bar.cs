#nullable enable

using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de la barra de abajo y sus ventanitas (D16c-B2): el reloj redondo del tiempo libre, los cuadros con
    /// emoji de Ciudad y de Tiempo libre, los planes con cara y las salidas de una estadística.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto de un cuadro de Tiempo libre: el emoji, el nombre y lo que cuesta.</summary>
        private const float LeisureTileHeight = 236f;

        /// <summary>El número rojo (o el punto, sin número) en la esquina de algo que te espera.</summary>
        public static void WaitingMark(RectTransform corner, int count)
        {
            RectTransform red = UiFactory.Child(corner, "Te espera");
            red.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            red.anchorMin = red.anchorMax = Vector2.one;
            float size = count > 0 ? 52f : 26f;
            red.sizeDelta = new Vector2(size, size);
            red.anchoredPosition = new Vector2(-2f, -2f);
            Image back = red.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.Waiting;
            back.raycastTarget = false;
            if (count > 0)
            {
                TextMeshProUGUI number = UiFactory.Label(red, count.ToString(), TextSize.Note, Theme.WaitingInk, FontStyles.Bold);
                UiFactory.Stretch(number.rectTransform);
                number.alignment = TextAlignmentOptions.Center;
            }
        }

        /// <summary>
        /// El botón redondo del tiempo libre, siempre al medio: el reloj, cuántos te quedan y un aro claro. Sobresale
        /// de la barra porque es tu otra moneda, aparte de la plata. Con una pantalla abierta sobre la barra va más
        /// chico y adentro (<paramref name="inside"/>), para que esa pantalla no lo corte por la mitad.
        /// </summary>
        public static void BarClock(RectTransform item, int left, bool inside)
        {
            float size = inside ? BarClockInside : BarClockSize;
            RectTransform ring = UiFactory.Child(item, "Aro");
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0f);
            ring.pivot = new Vector2(0.5f, 0f);
            ring.sizeDelta = new Vector2(size + 16f, size + 16f);
            ring.anchoredPosition = new Vector2(0f, 44f);
            Image edge = ring.gameObject.AddComponent<Image>();
            edge.sprite = Icons.Get(Icons.Disc);
            edge.color = Theme.Card;

            RectTransform disc = UiFactory.Child(ring, "Reloj");
            disc.anchorMin = disc.anchorMax = new Vector2(0.5f, 0.5f);
            disc.sizeDelta = new Vector2(size, size);
            Image back = disc.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.FreeTime;
            back.raycastTarget = false;
            RectTransform face = UiFactory.Column(disc, "Reloj y número", 0, inside ? -8 : -4);
            UiFactory.Stretch(face);
            VerticalLayoutGroup column = face.GetComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childForceExpandWidth = false;
            Icons.Place(face, Icons.FreeTime, inside ? 36f : 54f, Theme.FreeTimeOnChip);
            KeepWhole(UiFactory.Label(face, left.ToString(), inside ? TextSize.Body : TextSize.Title, Theme.FreeTimeOnChip, FontStyles.Bold));
        }

        /// <summary>El reloj de la barra destacado con un aro amarillo, para la guía: el mismo lugar y tamaño, encima del velo.</summary>
        public static void GuideClock(RectTransform layer, int left, UnityAction onClick)
        {
            RectTransform spot = UiFactory.Child(layer, "Tiempo libre destacado");
            spot.anchorMin = spot.anchorMax = new Vector2(0.5f, 0f);
            spot.pivot = new Vector2(0.5f, 0f);
            float size = BarClockSize + 40f;
            spot.sizeDelta = new Vector2(size, size);
            // El reloj de la barra empieza a 22 + 44 de su borde de abajo; este velo empieza donde la barra termina.
            spot.anchoredPosition = new Vector2(0f, BarClockBottom - BarHeight - 12f);
            Image ring = spot.gameObject.AddComponent<Image>();
            ring.sprite = Icons.Get(Icons.Disc);
            ring.color = Theme.Accent;
            BarClock(spot, left, false);
            RectTransform clock = (RectTransform)spot.Find("Aro");
            clock.anchorMin = clock.anchorMax = clock.pivot = new Vector2(0.5f, 0.5f);
            clock.anchoredPosition = Vector2.zero;
            Button button = spot.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            button.onClick.AddListener(onClick);
        }

        /// <summary>El borde amarillo sobre un botón cuadrado de la barra (Ciudad), para la guía.</summary>
        public static void GuideFrame(RectTransform item)
        {
            RectTransform frame = UiFactory.Child(item, "Destacado");
            frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(frame);
            frame.offsetMin = new Vector2(4f, -14f);
            frame.offsetMax = new Vector2(-4f, 14f);
            Soft(frame.gameObject, Theme.Accent, 40f).raycastTarget = false;
            RectTransform inside = UiFactory.Child(frame, "Fondo");
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(10f, 10f);
            inside.offsetMax = new Vector2(-10f, -10f);
            Soft(inside.gameObject, Theme.Card, 32f).raycastTarget = false;
        }

        /// <summary>El globo de la guía: la cara de quien te habla, su nombre y lo que te dice. Devuelve la columna, para agregarle un botón.</summary>
        public static RectTransform GuideBubble(RectTransform layer, Texture? face, string name, string text, float bottom)
        {
            RectTransform bubble = UiFactory.Column(layer, "Globo", 0, 26);
            bubble.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 38, 38);
            bubble.anchorMin = Vector2.zero;
            bubble.anchorMax = new Vector2(1f, 0f);
            bubble.pivot = new Vector2(0.5f, 0f);
            bubble.sizeDelta = new Vector2(-72f, 0f);
            bubble.anchoredPosition = new Vector2(0f, bottom);
            bubble.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Soft(bubble.gameObject, Theme.Card, 48f).raycastTarget = true;
            RectTransform row = Line(bubble, "Quién te habla");
            HorizontalLayoutGroup across = row.GetComponent<HorizontalLayoutGroup>();
            across.spacing = 34;
            across.childAlignment = TextAnchor.MiddleLeft;
            Carnet(row, face, 150);
            RectTransform words = UiFactory.Column(row, "Lo que te dice", 0, 8);
            LayoutElement size = words.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(words, name, TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            // El texto es del juego (no lo escribe el jugador) y marca en negrita el botón que hay que tocar.
            UiFactory.Label(words, text, TextSize.Body, Theme.Ink).richText = true;
            return bubble;
        }

        /// <summary>La primera vez que gastas tiempo libre: "9 → 8" en grande con su reloj y qué significa.</summary>
        public static RectTransform SpentCard(RectTransform layer, int before, int left, string title, string line)
        {
            RectTransform card = UiFactory.Column(layer, "Gasto", 0, 26);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(52, 52, 48, 48);
            card.anchorMin = new Vector2(0.08f, 0.5f);
            card.anchorMax = new Vector2(0.92f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = Vector2.zero;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Soft(card.gameObject, Theme.Card, 56f).raycastTarget = true;
            RectTransform row = Line(card, "Antes y ahora");
            HorizontalLayoutGroup across = row.GetComponent<HorizontalLayoutGroup>();
            across.spacing = 34;
            across.childAlignment = TextAnchor.MiddleCenter;
            Icons.Place(row, Icons.FreeTime, 100f, Theme.FreeTime);
            KeepWhole(UiFactory.Label(row, before.ToString(), TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold));
            KeepWhole(UiFactory.Label(row, "→", TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold));
            KeepWhole(UiFactory.Label(row, left.ToString(), TextSize.BigTitle, Theme.FreeTime, FontStyles.Bold));
            UiFactory.Label(card, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            UiFactory.Label(card, line, TextSize.Body, Theme.Ink).alignment = TextAlignmentOptions.Center;
            return card;
        }

        /// <summary>El alto de la barra de abajo.</summary>
        public const float BarHeight = 194f;

        /// <summary>Dónde empieza el reloj, contando desde el borde de abajo de la barra: su margen más el nombre del botón.</summary>
        private const float BarClockBottom = 66f;

        /// <summary>El ancho del reloj de la barra.</summary>
        private const float BarClockSize = 156f;

        /// <summary>El ancho del reloj cuando hay una pantalla abierta sobre la barra: cabe entero adentro.</summary>
        private const float BarClockInside = 108f;

        /// <summary>El reloj del tiempo libre en redondo, con cuántos te quedan al lado (arriba de su ventanita).</summary>
        public static RectTransform ClockDisc(Transform parent, int left, float size)
        {
            RectTransform disc = UiFactory.Child(parent, "Reloj");
            Image back = disc.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.FreeTime;
            back.raycastTarget = false;
            LayoutElement box = disc.gameObject.AddComponent<LayoutElement>();
            box.minWidth = box.preferredWidth = box.minHeight = box.preferredHeight = size;
            box.flexibleWidth = 0f;
            disc.sizeDelta = new Vector2(size, size);

            RectTransform inside = Line(disc, "Reloj y número");
            UiFactory.Stretch(inside);
            HorizontalLayoutGroup row = inside.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 6;
            Icons.Place(inside, Icons.FreeTime, size * 0.36f, Theme.FreeTimeOnChip);
            KeepWhole(UiFactory.Label(inside, left.ToString(), TextSize.Subtitle, Theme.FreeTimeOnChip, FontStyles.Bold));
            return disc;
        }

        /// <summary>Un cuadro de Ciudad: el emoji, lo que haces ("Ver a un médico") y dónde o cómo está.</summary>
        public static RectTransform NeedTile(Transform parent, CityNeedView need, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, need.Verb, 0, 8);
            tile.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 24, 26, 28);
            Image back = Soft(tile.gameObject, Theme.Option, 40f);
            LayoutElement size = tile.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            size.minHeight = 250f;
            RectTransform top = Line(tile, "Dibujo");
            if (Theme.LightMode)
            {
                EmojiIcon(top, need.Icon, 84f);
            }
            else
            {
                // De noche, sobre un cuadro claro: los dibujos oscuros (el fonendoscopio) no se veían.
                IconTile(top, need.Icon, 100f, Theme.EmojiPlate);
            }

            UiFactory.Label(tile, need.Verb, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(tile, need.Line, TextSize.Note, Theme.MutedInk);
            if (need.Badge > 0)
            {
                RectTransform corner = UiFactory.Child(tile, "Esquina");
                corner.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(corner);
                corner.offsetMax = new Vector2(-34f, -34f);
                WaitingMark(corner, need.Badge);
            }

            Touch(tile, back, onClick);
            return tile;
        }

        /// <summary>Un hueco del ancho de un cuadro, para que la última fila no estire los suyos.</summary>
        public static void EmptyTile(Transform parent)
        {
            RectTransform gap = UiFactory.Child(parent, "Hueco");
            LayoutElement size = gap.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
        }

        /// <summary>Una actividad de Tiempo libre: el emoji, su nombre corto y su precio. Si no alcanza, se ve apagada y lo dice al tocarla.</summary>
        public static RectTransform LeisureTile(Transform parent, LeisureActivityView activity, UnityAction onClick)
        {
            RectTransform tile = UiFactory.Column(parent, activity.Label, 0, 4);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 20, 14);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            Image back = Soft(tile.gameObject, Theme.Option, 40f);
            LayoutElement size = tile.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            size.minHeight = LeisureTileHeight;
            EmojiIcon(tile, activity.Icon, 92f);
            TextMeshProUGUI name = UiFactory.Label(tile, activity.Label, TextSize.Note, Theme.Ink, FontStyles.Bold);
            name.alignment = TextAlignmentOptions.Center;
            name.maxVisibleLines = 2;
            TextMeshProUGUI price = UiFactory.Label(tile, activity.Price, TextSize.Note, Theme.MutedInk);
            price.alignment = TextAlignmentOptions.Center;
            price.maxVisibleLines = 2;
            if (!activity.CanAfford)
            {
                tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
            }

            Touch(tile, back, onClick);
            return tile;
        }

        /// <summary>Un plan con alguien: su cara, qué es, por qué ahora y lo que cuesta.</summary>
        public static RectTransform PlanCard(Transform parent, Texture? face, LeisurePlanView plan, UnityAction onClick)
        {
            RectTransform card = Line(parent, plan.Title);
            HorizontalLayoutGroup row = card.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(22, 26, 20, 20);
            row.spacing = 26;
            Image back = Soft(card.gameObject, Theme.Option, 40f);
            FaceShape(card, face, 132f);
            RectTransform text = UiFactory.Column(card, "Qué y por qué", 0, 4);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, plan.Title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(text, plan.Reason, TextSize.Note, Theme.MutedInk);
            CostLine(text, plan.Activity.FreeTimeCost, plan.Activity.Price, Theme.FreeTime, Theme.Ink);
            EmojiIcon(card, plan.Activity.Icon, 84f);
            Touch(card, back, onClick);
            return card;
        }

        /// <summary>
        /// Una fila clara con su dibujo, un título y una línea. Con <paramref name="onClick"/> se toca y lleva la flecha;
        /// sin él se le puede agregar algo a la derecha (un interruptor).
        /// </summary>
        public static RectTransform EmojiRow(Transform parent, string emoji, string title, string? line, Color ink, UnityAction? onClick)
        {
            RectTransform card = Line(parent, title);
            HorizontalLayoutGroup row = card.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(28, 28, 18, 18);
            row.spacing = 26;
            row.childAlignment = TextAnchor.MiddleLeft;
            card.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight + 24;
            Image back = Soft(card.gameObject, Theme.Option, 36f);
            EmojiIcon(card, emoji, 80f);
            RectTransform text = UiFactory.Column(card, "Texto", 0, 2);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, title, TextSize.Emphasis, ink, FontStyles.Bold);
            if (line != null)
            {
                UiFactory.Label(text, line, TextSize.Note, Theme.MutedInk);
            }

            if (onClick != null)
            {
                KeepWhole(UiFactory.Label(card, "›", TextSize.Title, Theme.MutedInk, FontStyles.Bold));
                Touch(card, back, onClick);
            }

            return card;
        }

        /// <summary>
        /// Una línea del porqué: qué pasó, qué elegiste ahí y, a la derecha, cuánto movió con su ▲ o ▼ (nunca solo el
        /// color). Debajo lleva una raya, como una boleta.
        /// </summary>
        public static RectTransform WhyRow(Transform parent, WhyLineView why)
        {
            RectTransform line = Line(parent, why.Text);
            HorizontalLayoutGroup row = line.GetComponent<HorizontalLayoutGroup>();
            row.spacing = 26;
            row.childAlignment = TextAnchor.MiddleLeft;
            RectTransform text = UiFactory.Column(line, "Qué pasó", 0, 2);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, why.Text, TextSize.Body, Theme.Ink);
            if (why.Detail.Length > 0)
            {
                UiFactory.Label(text, why.Detail, TextSize.Note, Theme.MutedInk);
            }

            KeepWhole(UiFactory.Label(line, why.Amount, TextSize.Emphasis, why.Good ? Theme.Good : Theme.Bad, FontStyles.Bold));
            RectTransform rule = UiFactory.Child(parent, "Raya");
            rule.gameObject.AddComponent<Image>().color = Theme.Rule;
            LayoutElement thin = rule.gameObject.AddComponent<LayoutElement>();
            thin.minHeight = thin.preferredHeight = 3f;
            return line;
        }

        /// <summary>Una salida de una estadística: qué haces, qué te da y en qué parte del juego está.</summary>
        public static RectTransform ExitRow(Transform parent, StatExitView exit, UnityAction onClick)
        {
            RectTransform card = Line(parent, exit.Verb);
            HorizontalLayoutGroup row = card.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(24, 24, 14, 14);
            row.spacing = 22;
            card.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
            Image back = Soft(card.gameObject, Theme.Option, 36f);
            EmojiIcon(card, exit.Icon, 72f);
            RectTransform text = UiFactory.Column(card, "Qué haces", 0, 2);
            LayoutElement size = text.gameObject.AddComponent<LayoutElement>();
            size.minWidth = 0f;
            size.flexibleWidth = 1f;
            UiFactory.Label(text, exit.Verb, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(text, exit.Line, TextSize.Note, Theme.MutedInk);
            KeepWhole(UiFactory.Label(card, exit.Where + " ›", TextSize.Note, Theme.Ink, FontStyles.Bold));
            Touch(card, back, onClick);
            return card;
        }
    }
}
