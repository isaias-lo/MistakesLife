#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de Trabajo (D16c, parte 3, bocetos aprobados por Isaias el 27-12-2026): tu empresa como una fila que se
    /// toca, la tarea del mes en un papelito pegado, el medidor de cómo te ve tu jefa y las casillas del equipo.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto de la fila de la empresa.</summary>
        public const float CompanyRowHeight = 148f;

        /// <summary>Ancho del medidor de media luna.</summary>
        private const float DialWidth = 270f;

        private const float DialThick = 34f;

        /// <summary>Tu empresa: el dibujo de tu carrera, su nombre, tu cargo y la flecha. Tocarla abre todo lo que puedes hacer ahí.</summary>
        public static RectTransform CompanyRow(Transform parent, string? icon, string name, string about, string link, UnityAction onClick)
        {
            RectTransform row = Line(parent, "Tu empresa");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 30, 18, 18);
            layout.spacing = 26;
            layout.childAlignment = TextAnchor.MiddleLeft;
            row.gameObject.AddComponent<LayoutElement>().minHeight = CompanyRowHeight;
            Image back = Soft(row.gameObject, Theme.Card, 44f);
            CompanyMark(row, icon);
            RectTransform text = Stack(row, "Empresa", 0);
            LayoutElement room = text.gameObject.AddComponent<LayoutElement>();
            room.minWidth = 0f;
            room.flexibleWidth = 1f;
            OneLine(UiFactory.Label(text, name, TextSize.Emphasis, Theme.Ink, FontStyles.Bold));
            if (about.Length > 0)
            {
                OneLine(UiFactory.Label(text, about, TextSize.Note, Theme.MutedInk));
            }

            KeepWhole(UiFactory.Label(row, link + " ›", TextSize.Body, Theme.Ink, FontStyles.Bold));
            Touch(row, back, onClick);
            return row;
        }

        /// <summary>El sello de la empresa: el dibujo de tu carrera u oficio sobre un cuadrado de la marca.</summary>
        public static void CompanyMark(Transform parent, string? icon)
        {
            RectTransform mark = UiFactory.Child(parent, "Sello");
            LayoutElement size = mark.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = 108f;
            Soft(mark.gameObject, Theme.Brand, 28f).raycastTarget = false;

            // Sin grupo de diseño dentro: uno achicaba el sello al tamaño del dibujo.
            RectTransform drawing = icon != null ? EmojiIcon(mark, icon, 66f).rectTransform : Icons.Place(mark, Icons.Work, 66f, Theme.BrandInk).rectTransform;
            drawing.anchorMin = drawing.anchorMax = new Vector2(0.5f, 0.5f);
            drawing.anchoredPosition = Vector2.zero;
        }

        private static void OneLine(TextMeshProUGUI label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>Un papelito amarillo pegado con cinta y un poco chueco: la tarea del mes.</summary>
        public static RectTransform StickyNote(Transform parent, string kicker, Texture? face, string who, string title, string text)
        {
            RectTransform note = UiFactory.Column(parent, "Papelito", 0, 10);
            note.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(38, 38, 40, 34);
            Soft(note.gameObject, Theme.Sticky, 10f).raycastTarget = false;
            note.localEulerAngles = new Vector3(0f, 0f, 0.8f);

            RectTransform tape = UiFactory.Child(note, "Cinta");
            tape.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            tape.anchorMin = tape.anchorMax = new Vector2(0.5f, 1f);
            tape.sizeDelta = new Vector2(190f, 46f);
            Image strip = tape.gameObject.AddComponent<Image>();
            strip.color = Theme.StickyTape;
            strip.raycastTarget = false;

            RectTransform head = Line(note, "Quién te la dio");
            head.GetComponent<HorizontalLayoutGroup>().spacing = 14;
            UiFactory.Label(head, kicker.ToUpperInvariant(), TextSize.Note, Theme.StickyMutedInk, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            if (who.Length > 0)
            {
                if (face != null)
                {
                    FaceShape(head, face, 70f);
                }

                KeepWhole(UiFactory.Label(head, who, TextSize.Note, Theme.PaperInk));
            }

            UiFactory.Label(note, title, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            if (text.Length > 0)
            {
                TextMeshProUGUI story = UiFactory.Label(note, text, TextSize.Body, Theme.PaperInk);
                story.maxVisibleLines = 4;
            }

            return note;
        }

        /// <summary>Cómo te ve tu jefa: el medidor de media luna con su número, y la frase que lo explica.</summary>
        public static RectTransform BossDial(Transform parent, Texture? face, string title, int value, string phrase, string? next, Color fill, UnityAction onClick)
        {
            RectTransform card = Line(parent, title);
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 26, 26);
            layout.spacing = 32;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Image back = Soft(card.gameObject, Theme.Card);

            RectTransform dial = UiFactory.Child(card, "Medidor");
            LayoutElement size = dial.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = DialWidth;
            size.minHeight = size.preferredHeight = (DialWidth / 2f) + 8f;
            HalfDisc(dial, "Fondo", DialWidth, Theme.BarBack, 1f);
            HalfDisc(dial, "Valor", DialWidth, fill, value / 100f);
            HalfDisc(dial, "Centro", DialWidth - (DialThick * 2f), Theme.Card, 1f);
            TextMeshProUGUI number = UiFactory.Label(dial, value.ToString(), TextSize.BigTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            number.alignment = TextAlignmentOptions.Bottom;
            UiFactory.Stretch(number.rectTransform);

            RectTransform text = Stack(card, "Jefatura", 10);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            RectTransform head = Line(text, "Quién");
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 16;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            if (face != null)
            {
                FaceShape(head, face, 78f);
            }

            UiFactory.Label(head, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(text, phrase, TextSize.Body, Theme.MutedInk);
            if (next != null)
            {
                UiFactory.Label(text, next, TextSize.Note, Theme.Ink, FontStyles.Bold);
            }

            Touch(card, back, onClick);
            return card;
        }

        /// <summary>Medio disco apoyado abajo, lleno de izquierda a derecha hasta <paramref name="share"/>.</summary>
        private static void HalfDisc(RectTransform dial, string name, float width, Color color, float share)
        {
            RectTransform disc = UiFactory.Child(dial, name);
            disc.anchorMin = disc.anchorMax = new Vector2(0.5f, 0f);
            disc.anchoredPosition = new Vector2(0f, 4f);
            disc.sizeDelta = new Vector2(width, width);
            Image image = disc.gameObject.AddComponent<Image>();
            image.sprite = Icons.Get(Icons.Disc);
            image.color = color;
            image.raycastTarget = false;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Left;
            image.fillClockwise = true;
            image.fillAmount = Mathf.Clamp01(share) * 0.5f;
        }

        // ─── El equipo por jerarquía ───

        /// <summary>Una casilla del mapa del equipo: su cara, su nombre y qué es tuyo. La tuya, con borde amarillo.</summary>
        public static RectTransform TeamBox(Transform parent, Texture? face, string name, string note, bool you, UnityAction? onClick, Color? noteInk = null)
        {
            RectTransform edge = UiFactory.Column(parent, name, 0, 0);
            edge.GetComponent<VerticalLayoutGroup>().padding = you ? new RectOffset(9, 9, 9, 9) : new RectOffset(4, 4, 4, 4);
            LayoutElement width = edge.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
            Soft(edge.gameObject, you ? Theme.Accent : Theme.Rule, 40f).raycastTarget = false;
            RectTransform box = UiFactory.Column(edge, "Casilla", 0, 6);
            VerticalLayoutGroup layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 18, 16);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            Image back = Soft(box.gameObject, Theme.Card, 34f);
            FaceShape(box, face, 124f);
            OneLineCentered(UiFactory.Label(box, name, TextSize.Body, Theme.Ink, FontStyles.Bold));
            OneLineCentered(UiFactory.Label(box, note, TextSize.Note, noteInk ?? Theme.MutedInk));
            if (onClick != null)
            {
                Touch(box, back, onClick);
            }

            return edge;
        }

        /// <summary>El hueco de una casilla que no se usa, para que las demás no se estiren.</summary>
        public static void TeamGap(Transform parent)
        {
            LayoutElement width = UiFactory.Child(parent, "Hueco").gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0f;
            width.flexibleWidth = 1f;
        }

        /// <summary>La rama que baja de la jefatura al equipo.</summary>
        public static void TeamBranch(Transform parent)
        {
            RectTransform branch = UiFactory.Child(parent, "Rama");
            LayoutElement size = branch.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 44f;
            BranchLine(branch, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(5f, 0f));
            BranchLine(branch, new Vector2(0.16f, 0f), new Vector2(0.84f, 0f), new Vector2(0f, 5f));
        }

        private static void BranchLine(RectTransform branch, Vector2 from, Vector2 to, Vector2 thick)
        {
            RectTransform line = UiFactory.Child(branch, "Línea");
            line.anchorMin = from;
            line.anchorMax = to;
            line.sizeDelta = thick;
            Image image = line.gameObject.AddComponent<Image>();
            image.color = Theme.Rule;
            image.raycastTarget = false;
        }

        /// <summary>Algo que puedes pedir, con su dibujo: abierto con lo que significa, cerrado con candado y desde cuándo, o con borde rojo si es serio.</summary>
        public static RectTransform AskRow(Transform parent, string title, string note, bool open, bool serious, string? icon, UnityAction onClick)
        {
            // Lo serio va con borde rojo, además de su palabra y su puerta: el color nunca va solo.
            Transform holder = parent;
            if (serious)
            {
                RectTransform edge = UiFactory.Column(parent, title, 0, 0);
                edge.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(5, 5, 5, 5);
                Soft(edge.gameObject, Theme.Bad, 46f).raycastTarget = false;
                holder = edge;
            }

            Color ink = serious ? Theme.Bad : open ? Theme.Ink : Theme.MutedInk;
            RectTransform row = Line(holder, title);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(34, 34, 24, 24);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Image back = Soft(row.gameObject, serious ? Theme.Card : Theme.Option, 42f);
            Icons.Place(row, Icons.Action(icon ?? string.Empty), 78f, ink);
            RectTransform text = Stack(row, "Texto", 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UiFactory.Label(text, title, TextSize.Emphasis, ink, FontStyles.Bold);
            if (note.Length > 0)
            {
                UiFactory.Label(text, note, TextSize.Note, Theme.MutedInk);
            }

            if (open)
            {
                KeepWhole(UiFactory.Label(row, "›", TextSize.Title, ink, FontStyles.Bold));
            }
            else
            {
                Icons.Place(row, Icons.Lock, 60f, Theme.MutedInk);
            }

            UnityEngine.UI.Button button = Touch(row, back, onClick)!;
            button.interactable = open;
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            return row;
        }
    }
}
