#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de las pantallas que se resumen en una sola (D16c, bocetos aprobados por Isaias el 27-12-2026): la
    /// cabecera liviana con lo que te queda de tiempo libre, las caras redondas en fila, las tarjetas blandas, los
    /// lugares con foto y la ventanita que sube desde abajo. Las usan Tu gente, Estudios y Trabajo.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Esquina de las tarjetas blandas (18 en un celular de 390 de ancho).</summary>
        public const float SoftCorner = 50f;

        /// <summary>Esquina de las fotos con forma de cuadrado blando.</summary>
        private const float PhotoCorner = 44f;

        /// <summary>Radio con que está dibujado <see cref="UiFactory.Rounded"/>: sirve para agrandarlo.</summary>
        private const float DrawnCorner = 28f;

        /// <summary>Alto máximo de una ventanita antes de deslizarse por dentro.</summary>
        private const float SheetMax = 1440f;

        /// <summary>Un fondo de esquinas blandas, del radio pedido.</summary>
        public static Image Soft(GameObject target, Color color, float corner = SoftCorner)
        {
            Image image = UiFactory.RoundedImage(target, color);
            image.pixelsPerUnitMultiplier = DrawnCorner / corner;
            return image;
        }

        /// <summary>Un fondo blando con borde, como lo que no es lo principal en los bocetos. Devuelve el relleno (lo que se aprieta).</summary>
        public static Image Framed(GameObject target, Color border, Color fill, float corner, float thick = 4f)
        {
            Soft(target, border, corner).raycastTarget = false;
            RectTransform inside = UiFactory.Child(target.transform, "Relleno");
            inside.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(thick, thick);
            inside.offsetMax = new Vector2(-thick, -thick);
            return Soft(inside.gameObject, fill, corner - thick);
        }

        /// <summary>
        /// La cabecera liviana: Volver en un círculo, el nombre y, a la derecha, la pastilla con el tiempo libre que te queda,
        /// clara y con el rosa solo en el reloj (se toca y abre "Tu tiempo libre").
        /// </summary>
        public static RectTransform SoftTop(Transform parent, string title, UnityAction onBack, string? freeTime = null, UnityAction? onFreeTime = null, bool overScene = false)
        {
            RectTransform bar = Line(parent, "Cabecera");
            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(38, 38, 32, 26);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            RoundButton(bar, "‹", "Volver", Theme.Card, onBack);
            RectTransform place = overScene ? TitlePill(bar) : bar;
            TextMeshProUGUI name = UiFactory.Label(place, title, overScene ? TextSize.Title : TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            if (overScene)
            {
                // Empuja el tiempo libre a la derecha sin estirar la pastilla del título.
                UiFactory.Child(bar, "Espacio").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            else
            {
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (!string.IsNullOrEmpty(freeTime))
            {
                RectTransform pill = UiFactory.Child(bar, "Tiempo libre");
                Image back = Soft(pill.gameObject, Theme.Card, 55f);
                HorizontalLayoutGroup inside = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
                inside.padding = new RectOffset(18, 34, 0, 0);
                inside.spacing = 18;
                inside.childAlignment = TextAnchor.MiddleCenter;
                inside.childControlWidth = true;
                inside.childControlHeight = true;
                inside.childForceExpandWidth = false;
                inside.childForceExpandHeight = false;
                LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = 112f;
                RectTransform badge = UiFactory.Child(pill, "Reloj");
                Soft(badge.gameObject, Theme.FreeTime, 28f).raycastTarget = false;
                LayoutElement badgeSize = badge.gameObject.AddComponent<LayoutElement>();
                badgeSize.minWidth = badgeSize.preferredWidth = badgeSize.minHeight = badgeSize.preferredHeight = 78f;
                RectTransform clock = Icons.Place(badge, Icons.FreeTime, 54f, Theme.FreeTimeOnChip).rectTransform;
                clock.anchorMin = clock.anchorMax = new Vector2(0.5f, 0.5f);
                clock.anchoredPosition = Vector2.zero;
                KeepWhole(UiFactory.Label(pill, freeTime!, TextSize.Body, Theme.Ink, FontStyles.Bold));
                Touch(pill, back, onFreeTime);
            }

            return bar;
        }

        /// <summary>La pastilla del título cuando va sobre la escena 3D: sin ella no se lee sobre el cielo de noche.</summary>
        private static RectTransform TitlePill(Transform bar)
        {
            RectTransform pill = UiFactory.Child(bar, "Pastilla del título");
            Soft(pill.gameObject, Theme.Card, 55f).raycastTarget = false;
            HorizontalLayoutGroup inside = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            inside.padding = new RectOffset(34, 34, 0, 0);
            inside.childAlignment = TextAnchor.MiddleCenter;
            inside.childControlWidth = true;
            inside.childControlHeight = true;
            inside.childForceExpandWidth = false;
            inside.childForceExpandHeight = false;
            LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 112f;
            size.flexibleWidth = 0f;
            return pill;
        }

        /// <summary>Un botón redondo con un signo (volver, cerrar), del tamaño de un botón.</summary>
        public static UnityEngine.UI.Button RoundButton(Transform parent, string mark, string name, Color color, UnityAction onClick)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            Image back = rect.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = color;
            LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = ButtonHeight;
            size.flexibleWidth = 0;
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            TextMeshProUGUI label = UiFactory.Label(rect, mark, TextSize.RoundMark, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        /// <summary>El título de una parte, con un enlace a la derecha si lleva a algo más ("Ver el barrio ›").</summary>
        public static RectTransform SoftSection(Transform parent, string title, string? link = null, UnityAction? onLink = null)
        {
            RectTransform line = Line(parent, title);
            line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI label = UiFactory.Label(line, title, TextSize.Emphasis, Theme.MutedInk, FontStyles.Bold | FontStyles.UpperCase);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (link != null && onLink != null)
            {
                RectTransform tap = UiFactory.Child(line, link);
                Image back = Soft(tap.gameObject, Theme.Option, 44f);
                HorizontalLayoutGroup inside = tap.gameObject.AddComponent<HorizontalLayoutGroup>();
                inside.padding = new RectOffset(28, 28, 0, 0);
                inside.childAlignment = TextAnchor.MiddleCenter;
                inside.childControlWidth = true;
                inside.childControlHeight = true;
                inside.childForceExpandWidth = false;
                inside.childForceExpandHeight = false;
                LayoutElement size = tap.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 100f;
                size.flexibleWidth = 0f;
                KeepWhole(UiFactory.Label(tap, link + " ›", TextSize.Note, Theme.Ink, FontStyles.Bold));
                Touch(tap, back, onLink);
            }

            return line;
        }

        /// <summary>Una tarjeta blanda en columna: una idea por tarjeta.</summary>
        public static RectTransform SoftCard(Transform parent, string name, int spacing = 24)
        {
            RectTransform card = UiFactory.Column(parent, name, 36, spacing);
            Soft(card.gameObject, Theme.Card).raycastTarget = false;
            return card;
        }

        /// <summary>La cara de alguien en un círculo (o en un cuadrado blando), con un anillo de color si se pide.</summary>
        public static RectTransform FaceShape(Transform parent, Texture? face, float size, Color? ring = null, bool round = true)
        {
            float outer = ring.HasValue ? size + 24f : size;
            RectTransform box = UiFactory.Child(parent, "Cara");
            LayoutElement fit = box.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = fit.preferredWidth = fit.minHeight = fit.preferredHeight = outer;
            fit.flexibleWidth = 0;
            box.sizeDelta = new Vector2(outer, outer);
            if (ring.HasValue)
            {
                // El anillo: un disco de color y encima uno del fondo; la foto queda separada, como en los estados.
                Centered(box, "Anillo", outer, ring.Value);
                Centered(box, "Separación", outer - 14f, Theme.Background);
            }

            RectTransform mask = UiFactory.Child(box, "Marco");
            mask.anchorMin = mask.anchorMax = new Vector2(0.5f, 0.5f);
            mask.sizeDelta = new Vector2(size, size);
            Image shape;
            if (round)
            {
                shape = mask.gameObject.AddComponent<Image>();
                shape.sprite = Icons.Get(Icons.Disc);
                shape.color = Theme.PhotoEmpty;
            }
            else
            {
                shape = Soft(mask.gameObject, Theme.PhotoEmpty, PhotoCorner);
            }

            shape.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (face != null)
            {
                RectTransform photo = UiFactory.Child(mask, "Foto");
                UiFactory.Stretch(photo);
                RawImage picture = photo.gameObject.AddComponent<RawImage>();
                picture.texture = face;
                // La foto carnet es 3 por 4: se toma el cuadrado de arriba, donde está la cara.
                picture.uvRect = new Rect(0f, 0.2f, 1f, 0.75f);
                picture.raycastTarget = false;
            }

            return box;
        }

        private static void Centered(RectTransform parent, string name, float size, Color color)
        {
            RectTransform disc = UiFactory.Child(parent, name);
            disc.anchorMin = disc.anchorMax = new Vector2(0.5f, 0.5f);
            disc.sizeDelta = new Vector2(size, size);
            Image image = disc.gameObject.AddComponent<Image>();
            image.sprite = Icons.Get(Icons.Disc);
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>
        /// Una cara con su nombre y una línea chica, como los estados de Instagram. El anillo avisa y la línea lo
        /// dice con palabras: el color nunca va solo.
        /// </summary>
        public static RectTransform FaceTile(Transform parent, Texture? face, string name, string note, Color? ring, Color noteInk, UnityAction onClick, float size = 156f)
        {
            RectTransform tile = UiFactory.Column(parent, name, 0, 8);
            VerticalLayoutGroup layout = tile.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            LayoutElement width = tile.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Image back = tile.gameObject.AddComponent<Image>();
            back.color = Color.clear;
            FaceShape(tile, face, size, ring);
            OneLineCentered(UiFactory.Label(tile, name, TextSize.Body, Theme.Ink, FontStyles.Bold));
            TextMeshProUGUI under = UiFactory.Label(tile, note, TextSize.Note, noteInk);
            under.alignment = TextAlignmentOptions.Top;
            under.maxVisibleLines = 2;
            Touch(tile, back, onClick);
            return tile;
        }

        private static void OneLineCentered(TextMeshProUGUI label)
        {
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>Lo que cuesta algo: el reloj rosa con su número y, si vale plata, el monto. En una línea.</summary>
        public static RectTransform CostLine(Transform parent, int freeTime, string? price, Color timeInk, Color priceInk, TextAnchor align = TextAnchor.MiddleLeft)
        {
            RectTransform line = UiFactory.Child(parent, "Costo");
            HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if (freeTime > 0)
            {
                Icons.Place(line, Icons.FreeTime, 44f, timeInk);
                KeepWhole(UiFactory.Label(line, freeTime.ToString(), TextSize.Note, timeInk, FontStyles.Bold));
            }

            if (!string.IsNullOrEmpty(price))
            {
                KeepWhole(UiFactory.Label(line, freeTime > 0 ? "· " + price : price!, TextSize.Note, priceInk, FontStyles.Bold));
            }

            return line;
        }

        /// <summary>Un botón blando con su texto al centro y su costo debajo: amarillo lo principal, con borde lo otro. Con <paramref name="strong"/> va en la letra de los títulos, como el botón final de una ventanita.</summary>
        public static UnityEngine.UI.Button SoftButton(Transform parent, string text, bool main, UnityAction onClick, int freeTime = 0, string? price = null, string? icon = null, bool strong = false, bool onNote = false)
        {
            RectTransform rect = UiFactory.Column(parent, text, 0, 4);
            VerticalLayoutGroup layout = rect.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 20, 20);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            Image back = onNote || main ? Soft(rect.gameObject, onNote ? Theme.Brand : Theme.Accent, 40f)
                : Framed(rect.gameObject, Theme.Rule, Theme.Card, 40f);
            LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 140f;
            size.minWidth = size.preferredWidth = 0f;
            size.flexibleWidth = 1f;
            Color ink = onNote ? Theme.BrandInk : main ? Theme.AccentText : Theme.Ink;
            if (icon != null)
            {
                RectTransform line = Line(rect, "Icono y texto");
                HorizontalLayoutGroup row = line.GetComponent<HorizontalLayoutGroup>();
                row.childAlignment = TextAnchor.MiddleCenter;
                row.spacing = 16;
                Icons.Place(line, icon, 56f, ink);
                UiFactory.Label(line, text, TextSize.Body, ink, FontStyles.Bold);
            }
            else
            {
                UiFactory.Label(rect, text, strong ? TextSize.Subtitle : TextSize.Emphasis, ink, strong ? FontStyles.Normal : FontStyles.Bold, strong ? Face.Title : Face.Body).alignment = TextAlignmentOptions.Center;
            }

            if (freeTime > 0 || !string.IsNullOrEmpty(price))
            {
                CostLine(rect, freeTime, price, main ? Theme.FreeTimeOnYours : Theme.FreeTime, ink, TextAnchor.MiddleCenter);
            }

            return Touch(rect, back, onClick)!;
        }

        /// <summary>Un lugar para salir: su foto 3D con el dibujo de lo que se hace, su nombre y lo que cuesta.</summary>
        public static RectTransform PlacePhotoCard(Transform parent, Texture? photo, string icon, string name, int freeTime, string price, UnityAction onClick)
        {
            RectTransform card = UiFactory.Column(parent, name, 0, 0);
            Image back = Soft(card.gameObject, Theme.Card, PhotoCorner);
            LayoutElement width = card.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            // La máscara de la tarjeta le recorta las esquinas de arriba a la foto.
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            RectTransform frame = WideShot(card, photo, 330f, false);
            RectTransform disc = UiFactory.Child(frame, "Qué se hace");
            disc.anchorMin = disc.anchorMax = disc.pivot = new Vector2(0f, 1f);
            disc.anchoredPosition = new Vector2(20f, -20f);
            disc.sizeDelta = new Vector2(88f, 88f);
            Image round = disc.gameObject.AddComponent<Image>();
            round.sprite = Icons.Get(Icons.Disc);
            round.color = Theme.Card;
            round.raycastTarget = false;
            Image drawing = Icons.Place(disc, icon, 54f, Theme.Ink);
            drawing.rectTransform.anchorMin = drawing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            drawing.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform text = UiFactory.Column(card, "Texto", 0, 6);
            text.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(26, 18, 20, 26);
            TextMeshProUGUI title = UiFactory.Label(text, name, TextSize.Body, Theme.Ink, FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            // El precio va en su línea: "Lo paga tu casa" no cabe al lado del reloj en una tarjeta tan angosta.
            CostLine(text, freeTime, null, Theme.FreeTime, Theme.Ink);
            UiFactory.Label(text, price, TextSize.Note, Theme.Ink, FontStyles.Bold);
            Touch(card, back, onClick);
            return card;
        }

        /// <summary>Una foto 3D a todo el ancho que llena su marco sin deformarse; con esquinas blandas si va sola.</summary>
        public static RectTransform WideShot(Transform parent, Texture? photo, float height, bool corners = true)
        {
            RectTransform frame = UiFactory.Child(parent, "Foto del lugar");
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            size.flexibleHeight = 0f;
            if (corners)
            {
                Soft(frame.gameObject, Theme.PhotoEmpty, PhotoCorner).raycastTarget = false;
                frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            }

            CoverImage(frame, "Foto", photo, 0.5f);
            return frame;
        }

        /// <summary>Alguien de tu familia en una pastilla: su cara, qué es tuyo y cómo está contigo, con palabras.</summary>
        public static RectTransform FacePill(Transform parent, Texture? face, string name, string word, Color wordInk, UnityAction onClick)
        {
            RectTransform pill = Line(parent, name);
            HorizontalLayoutGroup layout = pill.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 20, 20);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Image back = Soft(pill.gameObject, Theme.Card, 40f);
            LayoutElement width = pill.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            FaceShape(pill, face, 112f);
            RectTransform text = Stack(pill, "Texto", 0);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            TextMeshProUGUI title = UiFactory.Label(text, name, TextSize.Body, Theme.Ink, FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI under = UiFactory.Label(text, word, TextSize.Note, wordInk, FontStyles.Bold);
            under.textWrappingMode = TextWrappingModes.NoWrap;
            under.overflowMode = TextOverflowModes.Ellipsis;
            Touch(pill, back, onClick);
            return pill;
        }

        /// <summary>
        /// Las fichas de lo que cambia (▲ sube, ▼ baja, con sus palabras), una al lado de la otra; las que no caben
        /// pasan a la línea de abajo.
        /// </summary>
        public static void EffectChips(Transform parent, IEnumerable<(string Text, bool Good)> effects, float width)
        {
            RectTransform? line = null;
            float used = 0f;
            foreach ((string text, bool good) in effects)
            {
                RectTransform chip = UiFactory.Child(parent, text);
                HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(20, 22, 8, 8);
                layout.spacing = 10;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                Soft(chip.gameObject, good ? Theme.MomentGain : Theme.MomentLoss, 24f).raycastTarget = false;
                Color ink = good ? Theme.MomentGainInk : Theme.MomentLossInk;
                Arrow(chip, good, ink, 26f);
                TextMeshProUGUI label = UiFactory.Label(chip, text, TextSize.Note, ink, FontStyles.Bold);
                float wide = label.GetPreferredValues(text).x + 80f;
                if (line == null || used + wide > width)
                {
                    line = Line(parent, "Lo que cambia");
                    HorizontalLayoutGroup row = line.GetComponent<HorizontalLayoutGroup>();
                    row.spacing = 14;
                    row.childForceExpandWidth = false;
                    used = 0f;
                }

                used += wide + 14f;
                chip.SetParent(line, false);
            }
        }

        /// <summary>
        /// Algo que pueden hacer: su dibujo, qué es, lo que cuesta y lo que cambia. Si no te alcanza, no se puede
        /// tocar y dice por qué, con el candado.
        /// </summary>
        public static RectTransform DeedRow(Transform parent, string icon, string title, int freeTime, string? price, IEnumerable<(string Text, bool Good)> effects, string? blocked, UnityAction onClick)
        {
            RectTransform row = Line(parent, title);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 26, 28);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Image back = Soft(row.gameObject, Theme.Background, 44f);
            Color ink = blocked == null ? Theme.Ink : Theme.MutedInk;
            Icons.Place(row, blocked == null ? icon : Icons.Lock, 78f, ink);

            RectTransform text = Stack(row, "Texto", 14);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            RectTransform head = Line(text, "Título y costo");
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 16;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            UiFactory.Label(head, title, TextSize.Emphasis, ink, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            CostLine(head, freeTime, price, blocked == null ? Theme.FreeTime : ink, ink);
            if (blocked != null)
            {
                UiFactory.Label(text, blocked, TextSize.Note, ink);
            }
            else
            {
                EffectChips(text, effects, DeedChipsWidth);
            }

            UnityEngine.UI.Button button = Touch(row, back, onClick)!;
            button.interactable = blocked == null;
            // Apagado se nota por el candado y su motivo, no por quedar borroso.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            return row;
        }

        /// <summary>Ancho para las fichas de <see cref="DeedRow"/>: la pantalla menos los márgenes y el dibujo.</summary>
        private const float DeedChipsWidth = 820f;

        /// <summary>
        /// La ventanita que sube desde abajo: sombra detrás, la rayita para bajarla y el contenido, que se desliza si
        /// es largo. Se cierra tocando afuera. Devuelve la capa entera; el contenido va en <paramref name="body"/>.
        /// </summary>
        public static RectTransform HalfSheet(Transform parent, string name, UnityAction onClose, out RectTransform body)
        {
            RectTransform layer = UiFactory.Overlay(parent, name, Theme.PopupShade);
            UnityEngine.UI.Button outside = layer.gameObject.AddComponent<UnityEngine.UI.Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(onClose);

            const int hidden = 80;
            RectTransform box = UiFactory.Column(layer, "Ventanita", 0, 22);
            Soft(box.gameObject, Theme.Card, 72f).raycastTarget = true;
            box.gameObject.AddComponent<UnityEngine.UI.Button>().transition = Selectable.Transition.None;
            VerticalLayoutGroup layout = box.GetComponent<VerticalLayoutGroup>();
            // Las esquinas de abajo quedan fuera de la pantalla: la ventanita parece salir del borde.
            layout.padding = new RectOffset(44, 44, 26, hidden + 36);
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.sizeDelta = Vector2.zero;
            box.anchoredPosition = new Vector2(0f, -hidden);
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform handle = Line(box, "Rayita");
            handle.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            RectTransform dash = UiFactory.Child(handle, "Raya");
            Soft(dash.gameObject, Theme.Rule, 7f).raycastTarget = false;
            LayoutElement dashSize = dash.gameObject.AddComponent<LayoutElement>();
            dashSize.minWidth = dashSize.preferredWidth = 122f;
            dashSize.minHeight = dashSize.preferredHeight = 14f;

            body = ScrollBody(box, 26, SheetMax);
            return layer;
        }

        /// <summary>El contenido de una ventanita: crece con lo que tiene y, pasado su máximo, se desliza por dentro.</summary>
        private static RectTransform ScrollBody(RectTransform box, int spacing, float max)
        {
            RectTransform view = UiFactory.Child(box, "Vista");
            view.gameObject.AddComponent<RectMask2D>();
            Image drag = view.gameObject.AddComponent<Image>();
            drag.color = Color.clear;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform body = UiFactory.Column(view, "Contenido", 0, spacing);
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.pivot = new Vector2(0.5f, 1f);
            body.offsetMin = body.offsetMax = Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = view;
            scroll.content = body;
            SheetHeight height = view.gameObject.AddComponent<SheetHeight>();
            height.Content = body;
            height.Max = max;
            return body;
        }

        /// <summary>Un recorte de lo último que vivieron: la foto del lugar al lado y lo que pasó.</summary>
        public static RectTransform Memory(Transform parent, Texture? photo, string title, string text)
        {
            RectTransform row = Line(parent, "Recuerdo");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 26, 22, 22);
            layout.spacing = 26;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Soft(row.gameObject, Theme.Background, 40f).raycastTarget = false;
            if (photo != null)
            {
                RectTransform frame = WideShot(row, photo, 150f);
                LayoutElement size = frame.GetComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 220f;
                size.flexibleWidth = 0f;
            }

            RectTransform words = Stack(row, "Texto", 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(words, title, TextSize.Note, Theme.MutedInk, FontStyles.Bold);
            UiFactory.Label(words, text, TextSize.Body, Theme.Ink);
            return row;
        }

        /// <summary>Hace que una pieza se toque entera; sin acción, no recibe toques.</summary>
        private static UnityEngine.UI.Button? Touch(RectTransform target, Image back, UnityAction? onClick)
        {
            if (onClick == null)
            {
                back.raycastTarget = false;
                return null;
            }

            UnityEngine.UI.Button button = target.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            return button;
        }
    }
}
