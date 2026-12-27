#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas comunes de la identidad "diario y expediente de tu vida" (docs/diseno-juego.md,
    /// "Identidad visual"; roadmap D15, paso 1). Toda pantalla nueva se arma con estas piezas,
    /// así todas se ven iguales y un rediseño se hace cambiando este archivo:
    /// <list type="bullet">
    /// <item><see cref="Button"/> y <see cref="Option"/>: el único botón del juego, recto (amarillo, borde de tinta o borde rojo), y la opción de un momento.</item>
    /// <item><see cref="TopBar"/> y <see cref="BottomBar"/>: las franjas de arriba (título y Volver) y de abajo (los grupos), del color del fondo.</item>
    /// <item><see cref="Header"/> y <see cref="Masthead"/>: la cabecera de diario, con una línea fina abajo.</item>
    /// <item><see cref="Clipping"/>: un recorte de diario en papel (lo que pasa, una noticia), que se puede tocar.</item>
    /// <item><see cref="BigNumber"/>: el número grande con que empieza una pantalla de plata.</item>
    /// <item><see cref="Row"/>: una fila de lista con su línea fina arriba y su valor a la derecha.</item>
    /// <item><see cref="CaseFile"/>: la ficha de expediente (hora, lugar, con quién).</item>
    /// <item><see cref="Stamp"/>: el timbre rojo de lo que queda registrado.</item>
    /// <item><see cref="Band"/>: la franja "Última hora" (roja) o de una buena noticia (verde).</item>
    /// <item><see cref="Photo"/>: una foto a color (el presente) o en blanco y negro con trama (el pasado).</item>
    /// <item><see cref="PhotoCard"/>: un clasificado, foto a la izquierda y dos líneas (qué es y cuánto cuesta).</item>
    /// <item><see cref="Tabs"/>: las pestañas para filtrar una lista.</item>
    /// <item><see cref="Carnet"/>, <see cref="PersonRow"/> y <see cref="PersonHead"/>: la foto carnet de una persona, su fila en una lista y la cabeza de su ficha.</item>
    /// <item><see cref="Meter"/>: una barra recta y fina (qué tan unidos están).</item>
    /// <item><see cref="Section"/>: el título chico de una parte de la pantalla.</item>
    /// <item><see cref="ActionRow"/> y <see cref="Changes"/>: algo que puedes hacer, en una fila, con lo que cuesta y lo que trae.</item>
    /// </list>
    /// Solo forma y color: nada de reglas del juego. Los colores salen de <see cref="Theme"/>,
    /// los tamaños de <see cref="TextSize"/> y las letras de <see cref="Fonts"/>.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Alto mínimo del botón: 46 en un celular de 390 de ancho (aquí la pantalla mide 1080).</summary>
        public const int ButtonHeight = 128;

        /// <summary>Esquina del botón: casi recta, como un recorte de papel.</summary>
        private const int ButtonCorner = 4;

        /// <summary>Grosor del borde de los botones sin relleno y del timbre.</summary>
        private const int BorderWidth = 5;

        /// <summary>Grosor de la línea fina de las filas y de la cabecera.</summary>
        private const int ThinLine = 2;

        /// <summary>Ancho de la raya amarilla de antes y ahora.</summary>
        private const int BeforeAfterLine = 8;

        /// <summary>Lado de la foto cuadrada de un recorte del pasado.</summary>
        private const int PastPhotoSide = 240;

        /// <summary>Grosor de la línea amarilla bajo la pestaña marcada.</summary>
        private const int TabLine = 6;

        /// <summary>Lo que gira el timbre, como si lo hubieran puesto a mano.</summary>
        private const float StampTurn = 8f;

        /// <summary>Distancia entre los puntitos de la trama de imprenta.</summary>
        private const int DotSpacing = 16;

        /// <summary>Ancho y alto de la foto de un clasificado (<see cref="PhotoCard"/>).</summary>
        private const int CardPhotoWidth = 300;

        private const int CardPhotoHeight = 225;

        /// <summary>Alto de una foto a todo lo ancho, como la de un aviso abierto (D7b-1a).</summary>
        public const int WidePhotoHeight = 450;

        /// <summary>Ancho de la foto carnet en una fila de lista; el alto es un tercio más (3 por 4).</summary>
        private const int CarnetRowWidth = 120;

        /// <summary>Ancho de la foto carnet en la cabeza de una ficha.</summary>
        private const int CarnetHeadWidth = 210;

        /// <summary>Alto de la barra fina de <see cref="Meter"/>.</summary>
        private const int MeterHeight = 10;

        /// <summary>Alto de cada renglón del cuaderno y grosor de su línea.</summary>
        private const int RuleSpacing = 72;

        private const int RuleWidth = 3;

        /// <summary>Nombre del texto de una alternativa del cuaderno, para encontrarlo al corregirla.</summary>
        private const string NotebookAnswer = "Respuesta";

        /// <summary>Lo que se separa de su fila la raya amarilla de <see cref="MarkYours"/>.</summary>
        private const int YoursGap = 18;

        /// <summary>Lo apagada que se ve una fila que no se puede tocar.</summary>
        public const float DisabledAlpha = 0.45f;

        private static Sprite? _straight;
        private static Sprite? _frame;
        private static Sprite? _dots;
        private static Sprite? _ruled;
        private static Material? _pastMaterial;
        private static bool _pastMaterialTried;

        // ─── Botón ───

        /// <summary>
        /// El único botón del juego: recto, de 46 de alto como mínimo, con el texto en Source Serif.
        /// El amarillo suena solo al tocarlo (siempre el mismo sonido para la misma acción).
        /// </summary>
        /// <param name="hint">
        /// Lo que cuesta o lo que trae la opción, en letra de máquina a la derecha ("1 tarde",
        /// "$12.000"). Con pista el texto va a la izquierda, como las opciones de un momento.
        /// </param>
        /// <param name="outline">
        /// El borde y la letra de un botón sin relleno sobre un fondo que no cambia con el día y la noche
        /// (la Tienda, siempre oscura). Sin él, la tinta del tema.
        /// </param>
        public static UnityEngine.UI.Button Button(Transform parent, string text, ButtonKind kind, UnityAction onClick, string? hint = null, Color? outline = null)
        {
            RectTransform rect = UiFactory.Child(parent, "Boton");
            Image image = rect.gameObject.AddComponent<Image>();
            image.type = Image.Type.Sliced;
            if (kind == ButtonKind.Primary)
            {
                image.sprite = Straight;
                image.color = Theme.Accent;
            }
            else
            {
                image.sprite = Frame;
                image.fillCenter = false;
                image.color = kind == ButtonKind.Urgent ? Theme.Bad : outline ?? Theme.Ink;
            }

            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (kind == ButtonKind.Primary)
                {
                    Sounds.Play(Sound.WoodKnock);
                }

                onClick();
            });

            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 24, 24);
            layout.spacing = 24;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = hint == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            rect.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;

            Color ink = kind == ButtonKind.Primary ? Theme.AccentText : outline ?? Theme.Ink;
            TextMeshProUGUI label = UiFactory.Label(rect, text, TextSize.Emphasis, ink, FontStyles.Bold);
            if (hint == null)
            {
                label.alignment = TextAlignmentOptions.Center;
                return button;
            }

            label.alignment = TextAlignmentOptions.Left;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Color hintInk = kind == ButtonKind.Primary ? Theme.AccentText : Theme.MutedInk;
            TextMeshProUGUI note = UiFactory.Label(rect, hint, TextSize.Note, hintInk, FontStyles.Normal, Face.Mono);
            note.alignment = TextAlignmentOptions.Right;
            KeepWhole(note);
            return button;
        }

        /// <summary>
        /// El botón sin relleno sobre un papel claro (la hoja de la costumbre, idea 39): la misma forma
        /// recta, con borde y letra de tinta de papel para que se lea sobre el beige.
        /// </summary>
        public static UnityEngine.UI.Button PaperButton(Transform parent, string text, UnityAction onClick)
        {
            UnityEngine.UI.Button button = Button(parent, text, ButtonKind.Secondary, onClick);
            button.GetComponent<Image>().color = Theme.PaperInk;
            foreach (TextMeshProUGUI label in button.GetComponentsInChildren<TextMeshProUGUI>())
            {
                label.color = Theme.PaperInk;
            }

            return button;
        }

        /// <summary>
        /// Una opción de un momento: el mismo botón recto, con el texto a la izquierda y, si hay,
        /// una nota chica debajo (quién lo va a notar, qué abre). <see cref="ButtonKind.Primary"/>
        /// la pinta de amarillo (tu intuición); <see cref="ButtonKind.Urgent"/> le pone borde rojo.
        /// </summary>
        public static UnityEngine.UI.Button Option(Transform parent, string text, string? note, ButtonKind kind, UnityAction onClick)
        {
            RectTransform rect = UiFactory.Child(parent, "Opcion");
            Image image = rect.gameObject.AddComponent<Image>();
            image.type = Image.Type.Sliced;
            if (kind == ButtonKind.Primary)
            {
                image.sprite = Straight;
                image.color = Theme.Accent;
            }
            else
            {
                image.sprite = Frame;
                image.fillCenter = false;
                image.color = kind == ButtonKind.Urgent ? Theme.Bad : Theme.Ink;
            }

            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 26, 26);
            layout.spacing = 4;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            rect.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;

            bool yellow = kind == ButtonKind.Primary;
            UiFactory.Label(rect, text, TextSize.Emphasis, yellow ? Theme.AccentText : Theme.Ink, FontStyles.Bold);
            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(rect, note!, TextSize.Note, yellow ? Theme.AccentText : Theme.MutedInk, FontStyles.Italic);
            }

            return button;
        }

        // ─── Franjas de arriba y de abajo ───

        /// <summary>
        /// La franja de arriba de toda pantalla que no es la principal: del color del fondo, con el botón
        /// Volver (siempre en el mismo lugar, a la izquierda) y el título de la
        /// sección. Sin <paramref name="onBack"/> no hay botón Volver.
        /// </summary>
        public static RectTransform TopBar(Transform parent, string title, UnityAction? onBack)
        {
            RectTransform bar = UiFactory.Child(parent, "Franja de arriba");
            bar.gameObject.AddComponent<Image>().color = Theme.Background;
            HorizontalLayoutGroup layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 40, 24, 24);
            layout.spacing = 32;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            if (onBack != null)
            {
                RectTransform back = UiFactory.Child(bar, "Volver");
                Image backImage = back.gameObject.AddComponent<Image>();
                backImage.sprite = Straight;
                backImage.type = Image.Type.Sliced;
                backImage.color = Theme.Card;
                UnityEngine.UI.Button button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = backImage;
                button.onClick.AddListener(onBack);
                LayoutElement backSize = back.gameObject.AddComponent<LayoutElement>();
                backSize.minWidth = backSize.preferredWidth = ButtonHeight;
                backSize.minHeight = backSize.preferredHeight = ButtonHeight;
                TextMeshProUGUI arrow = UiFactory.Label(back, "‹", TextSize.BigTitle, Theme.Ink, FontStyles.Bold);
                UiFactory.Stretch(arrow.rectTransform);
                arrow.alignment = TextAlignmentOptions.Center;
            }

            TextMeshProUGUI name = UiFactory.Label(bar, title, TextSize.Title, Theme.Ink, FontStyles.UpperCase, Face.Title);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            return bar;
        }

        /// <summary>
        /// La franja de abajo: del color del fondo, con un botón por grupo (su ícono de <see cref="Icons"/> y
        /// su nombre). El grupo en que estás va con la tinta entera; los demás, apagados.
        /// </summary>
        /// <param name="selected">El número del grupo elegido (desde 0), o -1 si ninguno.</param>
        public static RectTransform BottomBar(Transform parent, IEnumerable<(string Icon, string Label, UnityAction OnClick)> groups, int selected)
        {
            RectTransform bar = UiFactory.Child(parent, "Franja de abajo");
            bar.gameObject.AddComponent<Image>().color = Theme.Background;
            HorizontalLayoutGroup layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 24);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            int index = 0;
            foreach ((string icon, string label, UnityAction onClick) in groups)
            {
                Color ink = index == selected ? Theme.Ink : Theme.MutedInk;
                RectTransform tab = UiFactory.Child(bar, label);
                Image touch = tab.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = tab.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
                LayoutElement tabSize = tab.gameObject.AddComponent<LayoutElement>();
                tabSize.minHeight = ButtonHeight;
                tabSize.preferredWidth = 1;
                tabSize.flexibleWidth = 1;

                VerticalLayoutGroup stack = tab.gameObject.AddComponent<VerticalLayoutGroup>();
                stack.spacing = 6;
                stack.childControlWidth = true;
                stack.childControlHeight = true;
                stack.childForceExpandWidth = false;
                stack.childForceExpandHeight = false;
                stack.childAlignment = TextAnchor.MiddleCenter;
                Icons.Place(tab, icon, 64, ink);
                TextMeshProUGUI name = UiFactory.Label(tab, label, TextSize.Note, ink, index == selected ? FontStyles.Bold : FontStyles.Normal);
                name.alignment = TextAlignmentOptions.Center;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                index++;
            }

            return bar;
        }

        // ─── Número grande ───

        /// <summary>
        /// El número grande con que empieza una pantalla (regla de forma 2: primero una imagen o un
        /// número grande): una línea chica arriba (qué es), el monto en letra de máquina grande, que
        /// nunca se corta, y una nota abajo. El verde o el rojo van con su signo en el monto.
        /// </summary>
        public static RectTransform BigNumber(Transform parent, string label, string amount, string? note = null, RowTone tone = RowTone.Normal)
        {
            RectTransform column = Stack(parent, "Numero grande", 6);
            UiFactory.Label(column, label, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            Color ink = tone switch
            {
                RowTone.Good => Theme.Good,
                RowTone.Bad => Theme.Bad,
                _ => Theme.Ink,
            };
            TextMeshProUGUI number = UiFactory.Label(column, amount, TextSize.Amount, ink, FontStyles.Bold, Face.Mono);
            number.textWrappingMode = TextWrappingModes.NoWrap;
            number.enableAutoSizing = true;
            number.fontSizeMin = TextSize.Title;
            number.fontSizeMax = TextSize.Amount;
            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(column, note!, TextSize.Body, Theme.MutedInk);
            }

            return column;
        }

        // ─── Recorte de diario ───

        /// <summary>
        /// Un recorte del pasado: a la izquierda la foto en blanco y negro con trama (tú, como eras
        /// ese día) y a la derecha el recorte con cuándo fue y qué pasó.
        /// </summary>
        public static RectTransform PastClipping(Transform parent, Texture? picture, string when, string text) =>
            PhotoClipping(parent, picture, true, when, text);

        /// <summary>
        /// Lo último que hizo tu costumbre (Vida ágil, P4a), en "Lo que pasa": la foto carnet en color de
        /// quien estaba y el recorte con el mes, el porqué y lo que hiciste.
        /// </summary>
        public static RectTransform HabitClipping(Transform parent, Texture? face, string when, string text) =>
            PhotoClipping(parent, face, false, when, text);

        private static RectTransform PhotoClipping(Transform parent, Texture? picture, bool past, string when, string text)
        {
            RectTransform row = UiFactory.Child(parent, "Recorte del pasado");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            RawImage photo = Photo(row, picture, past, PastPhotoSide);
            LayoutElement side = photo.GetComponent<LayoutElement>();
            side.minWidth = PastPhotoSide;
            side.preferredWidth = PastPhotoSide;
            side.flexibleWidth = 0;
            side.minHeight = PastPhotoSide;

            RectTransform clipping = Clipping(row, when, text);
            LayoutElement rest = clipping.gameObject.AddComponent<LayoutElement>();
            rest.minWidth = 0;
            rest.flexibleWidth = 1;
            return row;
        }

        /// <summary>
        /// Un recorte de diario en papel beige (Isaias, 29-11-2026: "que se sienta como de noticia"):
        /// cuándo fue en letra de máquina chica y qué pasó, en tinta sobre el papel. Con
        /// <paramref name="onClick"/> se puede tocar entero (por ejemplo, para abrir el diario).
        /// </summary>
        public static RectTransform Clipping(Transform parent, string when, string text, UnityAction? onClick = null)
        {
            RectTransform card = UiFactory.Child(parent, "Recorte");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 22, 24);
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            if (when.Length > 0)
            {
                UiFactory.Label(card, when, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(card, text, TextSize.Emphasis, Theme.PaperInk);
            if (onClick != null)
            {
                UnityEngine.UI.Button button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = paper;
                button.onClick.AddListener(onClick);
            }
            else
            {
                paper.raycastTarget = false;
            }

            return card;
        }

        // ─── Lo que hiciste por costumbre (P4a) ───

        /// <summary>
        /// La hoja "Lo que hiciste por costumbre" del capítulo (Vida ágil, boceto A aprobado por Isaias el
        /// 10-12-2026): un papel claro un poco girado, con el título en letra de máquina y cuántas
        /// decisiones tomó la costumbre en grande. Devuelve la columna donde van las líneas (<see cref="HabitLine"/>).
        /// </summary>
        public static RectTransform HabitSheet(Transform parent, string title, int count)
        {
            RectTransform sheet = Stack(parent, "Lo que hiciste por costumbre", 4);
            Image paper = sheet.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.HabitPaper;
            paper.raycastTarget = false;
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 32, 22, 26);
            sheet.localEulerAngles = new Vector3(0f, 0f, HabitTurn);

            RectTransform head = Line(sheet, "Título y cuántas");
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI label = UiFactory.Label(head, title, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI number = UiFactory.Label(head, count.ToString(), TextSize.Subtitle, Theme.PaperInk, FontStyles.Normal, Face.Title);
            KeepWhole(number);
            RectTransform rule = UiFactory.Child(sheet, "Línea");
            Image ink = rule.gameObject.AddComponent<Image>();
            ink.color = Theme.PaperInk;
            ink.raycastTarget = false;
            LayoutElement ruleSize = rule.gameObject.AddComponent<LayoutElement>();
            ruleSize.minHeight = ruleSize.preferredHeight = 4;
            return sheet;
        }

        /// <summary>
        /// Una decisión de la costumbre: la foto carnet de quien estaba (o el ícono del diario si fue sin
        /// nadie), el mes, lo que hiciste y un timbre chico que dice por qué; si salió de cómo eres, al lado el
        /// rasgo que pesó en palabras (idea 40). El color acompaña, nunca va solo.
        /// </summary>
        public static RectTransform HabitLine(Transform parent, Texture? face, string month, string choice, string reason, bool asLastTime, string trait = "")
        {
            RectTransform row = Line(parent, "Costumbre");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 16, 16);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.UpperLeft;
            if (face != null)
            {
                Carnet(row, face, HabitFaceWidth);
            }
            else
            {
                RectTransform blank = Stack(row, "Sin nadie", 0);
                Image back = blank.gameObject.AddComponent<Image>();
                back.sprite = Straight;
                back.type = Image.Type.Sliced;
                back.color = Theme.Paper;
                back.raycastTarget = false;
                LayoutElement size = blank.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = HabitFaceWidth;
                size.minHeight = size.preferredHeight = HabitFaceWidth * 4 / 3;
                size.flexibleWidth = 0;
            }

            RectTransform words = Stack(row, "Qué hiciste", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, month, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(words, choice, TextSize.Body, Theme.PaperInk, FontStyles.Bold);

            RectTransform stampRow = Line(words, "Por qué");
            stampRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            RectTransform stamp = Line(stampRow, "Timbre");
            HorizontalLayoutGroup stampLayout = stamp.GetComponent<HorizontalLayoutGroup>();
            stampLayout.padding = new RectOffset(14, 14, 4, 4);
            stamp.localEulerAngles = new Vector3(0f, 0f, HabitStampTurn);
            Image stampBack = stamp.gameObject.AddComponent<Image>();
            stampBack.sprite = Straight;
            stampBack.type = Image.Type.Sliced;
            stampBack.color = asLastTime ? Color.clear : Theme.HabitYouBack;
            stampBack.raycastTarget = false;
            Color stampInk = asLastTime ? Theme.HabitLastInk : Theme.HabitYouInk;
            RectTransform border = UiFactory.Child(stamp, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image frame = border.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = stampInk;
            frame.raycastTarget = false;
            TextMeshProUGUI word = UiFactory.Label(stamp, reason, TextSize.Note, stampInk, FontStyles.Bold, Face.Mono);
            KeepWhole(word);
            if (trait.Length > 0)
            {
                // Idea 40: al lado del timbre, el rasgo que pesó en palabras (nunca con número).
                stampRow.GetComponent<HorizontalLayoutGroup>().spacing = 16;
                TextMeshProUGUI why = UiFactory.Label(stampRow, trait, TextSize.Note, Theme.HabitYouInk, FontStyles.Italic);
                why.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            else
            {
                UiFactory.Child(stampRow, "Resto").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return row;
        }

        private const float HabitTurn = -0.6f;
        private const float HabitStampTurn = -2f;
        private const int HabitFaceWidth = 96;

        private const int HabitYearFaceWidth = 72;

        /// <summary>
        /// Tu año por costumbre (idea 41, de Spotify Wrapped, aprobada por Isaias el 10-12-2026): la
        /// tarjeta que llega después de tu año en cifras. El número grande de cosas que decidió tu
        /// costumbre, con quién (foto carnet y cuántas veces), lo que más repetiste y dos cajas que se
        /// comparan: cuántas repitieron lo tuyo y cuántas salieron de cómo eres. Todo dice con palabras
        /// qué es; el color solo acompaña.
        /// </summary>
        /// <param name="people">Foto, "Con Sebastián" o "Tú solo", y "5 veces".</param>
        /// <param name="trait">El rasgo que más pesó (idea 40), "Lo que más pesó: te cuesta decir que no"; vacío si ninguno.</param>
        public static RectTransform HabitYearCard(Transform parent, string kicker, int total, string totalLabel,
            string peopleTitle, IEnumerable<(Texture? Face, string Name, string Times)> people,
            string repeatTitle, string topChoice, string topTimes,
            string whyTitle, string asLastLabel, int asLast, string byNatureLabel, int byNature, string trait = "")
        {
            RectTransform card = Stack(parent, "Tu año por costumbre", 12);
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.HabitPaper;
            paper.raycastTarget = false;
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 32);
            card.localEulerAngles = new Vector3(0f, 0f, HabitTurn);

            UiFactory.Label(card, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            RectTransform big = Line(card, "Cuántas");
            big.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;
            TextMeshProUGUI number = UiFactory.Label(big, total.ToString(), TextSize.Score, Theme.PaperInk, FontStyles.Normal, Face.Title);
            KeepWhole(number);
            TextMeshProUGUI what = UiFactory.Label(big, totalLabel, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            what.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RuleOf(card, Theme.PaperInk, 4);

            bool any = false;
            foreach ((Texture? face, string name, string times) in people)
            {
                if (!any)
                {
                    UiFactory.Label(card, peopleTitle, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
                    any = true;
                }

                RectTransform row = Line(card, "Con quién");
                if (face != null)
                {
                    Carnet(row, face, HabitYearFaceWidth);
                }

                TextMeshProUGUI who = UiFactory.Label(row, name, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
                who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI count = UiFactory.Label(row, times, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Mono);
                count.alignment = TextAlignmentOptions.Right;
                KeepWhole(count);
            }

            if (topChoice.Length > 0)
            {
                RuleOf(card, Theme.PaperRule, 2);
                UiFactory.Label(card, repeatTitle, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
                RectTransform row = Line(card, "Lo que más repetiste");
                row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                TextMeshProUGUI choice = UiFactory.Label(row, "«" + topChoice + "»", TextSize.Body, Theme.PaperInk, FontStyles.Italic);
                choice.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI times = UiFactory.Label(row, topTimes, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
                KeepWhole(times);
            }

            RuleOf(card, Theme.PaperRule, 2);
            UiFactory.Label(card, whyTitle, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            RectTransform boxes = Line(card, "Por qué");
            boxes.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            HabitWhyBox(boxes, asLastLabel, asLast, Theme.HabitLastInk, Color.clear);
            HabitWhyBox(boxes, byNatureLabel, byNature, Theme.HabitYouInk, Theme.HabitYouBack);
            if (trait.Length > 0)
            {
                // Idea 40: el rasgo que más pesó en el año, en frase (los rasgos nunca muestran número).
                UiFactory.Label(card, trait, TextSize.Body, Theme.HabitYouInk, FontStyles.Italic);
            }

            return card;
        }

        /// <summary>Una caja de "Por qué" en tu año por costumbre: el número grande y lo que es, con su borde de timbre.</summary>
        private static void HabitWhyBox(Transform parent, string label, int count, Color ink, Color back)
        {
            RectTransform box = Stack(parent, "Caja", 2);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(18, 18, 12, 14);
            box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Image fill = box.gameObject.AddComponent<Image>();
            fill.sprite = Straight;
            fill.type = Image.Type.Sliced;
            fill.color = back;
            fill.raycastTarget = false;
            RectTransform border = UiFactory.Child(box, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image frame = border.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = ink;
            frame.raycastTarget = false;
            UiFactory.Label(box, count.ToString(), TextSize.Amount, ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(box, label, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
        }

        /// <summary>
        /// Una de tus costumbres (idea 39, de las instrucciones al asistente de Football Manager, aprobada
        /// por Isaias el 10-12-2026): la foto carnet de con quién pasa, lo que hace tu costumbre, cuántas
        /// veces y cuándo fue la última. Si la decides tú lleva el timbre "Decides tú" (con palabra, no solo
        /// color). Devuelve la columna de palabras, para poner debajo el botón que lo cambia.
        /// </summary>
        public static RectTransform HabitItem(Transform parent, Texture? face, string choice, string times, string last, string? stamp)
        {
            RectTransform card = Line(parent, "Una costumbre");
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20);
            layout.childAlignment = TextAnchor.UpperLeft;
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.HabitPaper;
            paper.raycastTarget = false;
            if (face != null)
            {
                Carnet(card, face, HabitFaceWidth);
            }

            RectTransform words = Stack(card, "Qué hace", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (stamp != null)
            {
                RectTransform stampRow = Line(words, "Fila del timbre");
                RectTransform mark = Line(stampRow, "Timbre");
                mark.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(14, 14, 4, 4);
                mark.localEulerAngles = new Vector3(0f, 0f, HabitStampTurn);
                Image back = mark.gameObject.AddComponent<Image>();
                back.sprite = Straight;
                back.type = Image.Type.Sliced;
                back.color = Theme.HabitYouBack;
                back.raycastTarget = false;
                RectTransform border = UiFactory.Child(mark, "Borde");
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(border);
                Image frame = border.gameObject.AddComponent<Image>();
                frame.sprite = Frame;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.color = Theme.HabitYouInk;
                frame.raycastTarget = false;
                TextMeshProUGUI word = UiFactory.Label(mark, stamp, TextSize.Note, Theme.HabitYouInk, FontStyles.Bold, Face.Mono);
                KeepWhole(word);
                UiFactory.Child(stampRow, "Resto").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            UiFactory.Label(words, choice, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            if (times.Length > 0)
            {
                UiFactory.Label(words, times, TextSize.Note, Theme.PaperInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(words, last, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            return words;
        }

        /// <summary>
        /// La racha de tu costumbre con una persona (idea 38, de Duolingo y Habitica, aprobada por Isaias
        /// el 10-12-2026), en su ficha: "4 veces seguidas" grande, lo que hace tu costumbre con ella y que
        /// la racha se rompe cuando decides tú. Un papel de costumbre chico, como un post-it.
        /// </summary>
        public static RectTransform HabitStreak(Transform parent, string title, string label, string choice, string note)
        {
            RectTransform strip = Stack(parent, "Racha de tu costumbre", 4);
            Image paper = strip.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.HabitPaper;
            paper.raycastTarget = false;
            strip.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 28, 18, 20);
            strip.localEulerAngles = new Vector3(0f, 0f, HabitTurn);
            UiFactory.Label(strip, title, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(strip, label, TextSize.Subtitle, Theme.HabitYouInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(strip, choice, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            UiFactory.Label(strip, note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            return strip;
        }

        // ─── Cabecera de diario ───

        /// <summary>
        /// La cabecera de una sección, como la de una página de diario: una línea chica arriba
        /// (la fecha, la sección), el titular en mayúscula y una línea fina abajo. (La doble línea
        /// blanca se sacó el 29-11-2026: a Isaias no le gustó.)
        /// </summary>
        public static RectTransform Header(Transform parent, string kicker, string title)
        {
            RectTransform column = Stack(parent, "Cabecera", 8);
            if (kicker.Length > 0)
            {
                UiFactory.Label(column, kicker, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(column, title, TextSize.ScreenTitle, Theme.Ink, FontStyles.UpperCase, Face.Title);
            Rule(column);
            return column;
        }

        /// <summary>
        /// La portada: el nombre del diario al centro, una línea chica abajo con lo de la
        /// izquierda y lo de la derecha (la fecha y el número) y una línea fina.
        /// Para el diario de tu mundo, el día que naces y el archivo de portadas.
        /// </summary>
        public static RectTransform Masthead(Transform parent, string title, string left, string right)
        {
            RectTransform column = Stack(parent, "Portada", 10);
            TextMeshProUGUI name = UiFactory.Label(column, title, TextSize.BigTitle, Theme.Ink, FontStyles.UpperCase, Face.Title);
            name.alignment = TextAlignmentOptions.Center;

            RectTransform line = Line(column, "Linea de la portada");
            TextMeshProUGUI leftText = UiFactory.Label(line, left, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            leftText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI rightText = UiFactory.Label(line, right, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            rightText.alignment = TextAlignmentOptions.Right;
            KeepWhole(rightText);

            Rule(column);
            return column;
        }

        /// <summary>Una línea fina de lado a lado (separa partes de una pantalla).</summary>
        public static RectTransform Rule(Transform parent)
        {
            return RuleOf(parent, Theme.Rule, ThinLine);
        }

        // ─── Fila ───

        /// <summary>
        /// Una fila de lista: línea fina arriba, el texto a la izquierda, el valor en letra de
        /// máquina a la derecha (un monto, una fecha, una nota) y, si hay, una nota chica abajo.
        /// Con <paramref name="onClick"/> la fila entera se puede tocar.
        /// </summary>
        public static RectTransform Row(Transform parent, string text, string? value = null, string? note = null, RowTone tone = RowTone.Normal, UnityAction? onClick = null)
        {
            RectTransform row = Stack(parent, "Fila", 0);
            Rule(row);

            RectTransform body = Stack(row, "Contenido", 6);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 24, 24);

            RectTransform line = Line(body, "Linea");
            TextMeshProUGUI label = UiFactory.Label(line, text, TextSize.Body, Theme.Ink);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (!string.IsNullOrEmpty(value))
            {
                Color ink = tone switch
                {
                    RowTone.Good => Theme.Good,
                    RowTone.Bad => Theme.Bad,
                    _ => Theme.Ink,
                };
                TextMeshProUGUI amount = UiFactory.Label(line, value!, TextSize.Body, ink, FontStyles.Normal, Face.Mono);
                amount.alignment = TextAlignmentOptions.Right;
                KeepWhole(amount);
            }

            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(body, note!, TextSize.Note, Theme.MutedInk);
            }

            if (onClick != null)
            {
                // Una imagen invisible recibe el toque en toda la fila, no solo sobre el texto.
                Image touch = row.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }

            return row;
        }

        // ─── Ficha de expediente ───

        /// <summary>
        /// La ficha de expediente de un momento grave: a la izquierda lo que se anota (HORA,
        /// LUGAR, CON) y a la derecha lo que pasó, todo en letra de máquina, entre dos líneas finas.
        /// </summary>
        public static RectTransform CaseFile(Transform parent, IEnumerable<(string Label, string Value)> lines)
        {
            RectTransform file = Stack(parent, "Ficha de expediente", 0);
            Rule(file);
            RectTransform body = Stack(file, "Datos", 8);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 20, 20);
            foreach ((string label, string value) in lines)
            {
                RectTransform line = Line(body, label);
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                TextMeshProUGUI name = UiFactory.Label(line, label, TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
                LayoutElement nameSize = name.gameObject.AddComponent<LayoutElement>();
                nameSize.minWidth = nameSize.preferredWidth = 200;
                TextMeshProUGUI text = UiFactory.Label(line, value, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            Rule(file);
            return file;
        }

        // ─── Timbre ───

        /// <summary>
        /// El timbre rojo de lo que queda registrado ("REGISTRADO", "DESPEDIDO"), un poco girado.
        /// No ocupa lugar en la columna: se pone encima, en la esquina pedida de su padre.
        /// </summary>
        /// <param name="corner">La esquina del padre donde va (por ejemplo (1, 0) es abajo a la derecha).</param>
        /// <param name="offset">Cuánto se corre desde esa esquina.</param>
        public static RectTransform Stamp(Transform parent, string text, Vector2 corner, Vector2 offset) =>
            Stamp(parent, text, corner, offset, Theme.Bad, Theme.StampBack, Face.Mono);

        /// <summary>
        /// Un timbre del color pedido (por ejemplo, el verde de "TE LLAMARON" en el portal de empleo).
        /// Se usa en las apps con marca propia; la palabra siempre dice lo que pasó.
        /// </summary>
        public static RectTransform Stamp(Transform parent, string text, Vector2 corner, Vector2 offset, Color ink, Color background, Face face, TMP_FontAsset? font = null)
        {
            RectTransform stamp = UiFactory.Child(parent, "Timbre");
            stamp.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            stamp.anchorMin = stamp.anchorMax = stamp.pivot = corner;
            stamp.anchoredPosition = offset;
            stamp.localEulerAngles = new Vector3(0f, 0f, StampTurn);

            Image backImage = stamp.gameObject.AddComponent<Image>();
            backImage.sprite = Straight;
            backImage.type = Image.Type.Sliced;
            backImage.color = background;
            backImage.raycastTarget = false;

            RectTransform border = UiFactory.Child(stamp, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image frame = border.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = ink;
            frame.raycastTarget = false;

            HorizontalLayoutGroup layout = stamp.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 12, 12);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fit = stamp.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI label = UiFactory.Label(stamp, text, TextSize.Emphasis, ink, font != null ? FontStyles.UpperCase : FontStyles.Bold | FontStyles.UpperCase, face);
            if (font != null)
            {
                label.font = font;
            }

            label.textWrappingMode = TextWrappingModes.NoWrap;
            return stamp;
        }

        // ─── Franja ───

        /// <summary>
        /// La franja de una noticia, de lado a lado: roja con "ÚLTIMA HORA" en un momento grave,
        /// verde en una buena noticia. El texto siempre dice qué es (el color nunca va solo).
        /// </summary>
        public static RectTransform Band(Transform parent, string text, BandKind kind)
        {
            RectTransform band = UiFactory.Child(parent, "Franja");
            band.gameObject.AddComponent<Image>().color = kind == BandKind.Breaking ? Theme.Bad : Theme.Good;
            HorizontalLayoutGroup layout = band.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 14, 14);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Color ink = kind == BandKind.Breaking ? Theme.BreakingInk : Theme.GoodBandInk;
            TextMeshProUGUI label = UiFactory.Label(band, text, TextSize.Note, ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            // Sin puntos suspensivos: si la franja se mide antes de tener ancho, el texto entero se
            // cortaba y la franja salía vacía. Los textos de una franja son cortos.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return band;
        }

        // ─── Foto ───

        /// <summary>
        /// Una foto (una cara, un lugar, la escena) del alto pedido. El presente va a color; lo que
        /// ya pasó (archivo de portadas, obituario, recuerdos) va en blanco y negro con la trama
        /// de puntitos de un diario impreso. Mientras no haya foto se ve el fondo de una foto vacía.
        /// </summary>
        public static RawImage Photo(Transform parent, Texture? picture, bool past, int height)
        {
            RectTransform rect = UiFactory.Child(parent, "Foto");
            LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = height;
            // El ancho lo pone la columna, no el tamaño de la imagen: dos fotos lado a lado miden lo mismo.
            size.minWidth = 0;
            size.preferredWidth = 1;
            size.flexibleWidth = 1;
            RawImage photo = rect.gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            photo.texture = picture;
            photo.color = picture == null ? Theme.PhotoEmpty : Color.white;

            RectTransform dots = UiFactory.Child(rect, "Trama");
            UiFactory.Stretch(dots);
            Image pattern = dots.gameObject.AddComponent<Image>();
            pattern.sprite = Dots;
            pattern.type = Image.Type.Tiled;
            pattern.color = Theme.PastDots;
            pattern.raycastTarget = false;

            SetPast(photo, past);
            return photo;
        }

        /// <summary>Pasa una foto hecha con <see cref="Photo"/> al pasado (blanco y negro con trama) o de vuelta al presente.</summary>
        public static void SetPast(RawImage photo, bool past)
        {
            photo.material = past ? PastMaterial : null;
            Transform? dots = photo.transform.Find("Trama");
            if (dots != null)
            {
                dots.gameObject.SetActive(past);
            }
        }

        /// <summary>Cambia la imagen de una foto hecha con <see cref="Photo"/> (por ejemplo, cuando el retrato ya está listo).</summary>
        public static void SetPicture(RawImage photo, Texture? picture)
        {
            photo.texture = picture;
            photo.color = picture == null ? Theme.PhotoEmpty : Color.white;
        }

        // ─── Íconos de cada trabajo ───

        /// <summary>
        /// Un ícono de emoji (D15-3d) del tamaño pedido, sacado de Resources/Iconos con <see cref="Emoji"/>.
        /// Es solo un dibujo: lo que significa va siempre escrito al lado.
        /// </summary>
        public static RawImage EmojiIcon(Transform parent, string emoji, float size)
        {
            RectTransform rect = UiFactory.Child(parent, "Icono " + emoji);
            LayoutElement layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = layout.minWidth = size;
            layout.preferredHeight = layout.minHeight = size;
            rect.sizeDelta = new Vector2(size, size);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Emoji.Get(emoji);
            image.color = image.texture == null ? Color.clear : Color.white;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// El ícono de un trabajo en su cuadro de color con esquinas redondeadas, como el ícono de
        /// una app: el emoji al centro, un poco más chico que el cuadro.
        /// </summary>
        public static RectTransform IconTile(Transform parent, string emoji, float size, Color color)
        {
            RectTransform tile = UiFactory.Child(parent, "Cuadro del icono");
            LayoutElement layout = tile.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = layout.minWidth = size;
            layout.preferredHeight = layout.minHeight = size;
            tile.sizeDelta = new Vector2(size, size);
            UiFactory.RoundedImage(tile.gameObject, color).pixelsPerUnitMultiplier = 0.9f;
            RawImage icon = EmojiIcon(tile, emoji, size * 0.62f);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            return tile;
        }

        /// <summary>
        /// Una tarjeta con borde y sombra dura corrida abajo a la derecha (la forma de las tarjetas de
        /// Laburo y Vacante). Devuelve la columna de adentro, donde van las cosas de la tarjeta.
        /// </summary>
        public static RectTransform ShadowCard(Transform parent, Color fill, Color border, Color shadow, int padding, int spacing,
            int borderWidth = 4, int shadowOffset = 10)
        {
            RectTransform holder = UiFactory.Child(parent, "Tarjeta con sombra");
            VerticalLayoutGroup holderLayout = holder.gameObject.AddComponent<VerticalLayoutGroup>();
            holderLayout.padding = new RectOffset(0, shadowOffset, 0, shadowOffset);
            holderLayout.childControlWidth = true;
            holderLayout.childControlHeight = true;
            holderLayout.childForceExpandWidth = true;
            holderLayout.childForceExpandHeight = false;

            RectTransform back = UiFactory.Child(holder, "Sombra");
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(back);
            back.offsetMin = new Vector2(shadowOffset, 0f);
            back.offsetMax = new Vector2(0f, -shadowOffset);
            UiFactory.RoundedImage(back.gameObject, shadow).raycastTarget = false;

            RectTransform edge = UiFactory.Column(holder, "Borde", borderWidth, 0, border);
            RectTransform inside = UiFactory.Column(edge, "Tarjeta", padding, spacing, fill);
            return inside;
        }

        /// <summary>
        /// Un aviso en una línea dentro de una tarjeta de app (la vitrina de tu búsqueda, D15-3g):
        /// el ícono de la pega, el cargo con la empresa abajo y el sueldo a la derecha. Se toca
        /// para abrirlo en la app. Los colores son los de la marca de la app.
        /// </summary>
        public static RectTransform PostingLine(Transform parent, string emoji, string title, string detail, string pay, Color ink, Color muted, UnityAction onClick)
        {
            RectTransform line = Line(parent, "Aviso");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 18, 18);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleLeft;
            EmojiIcon(line, emoji, 60f);

            RectTransform text = Stack(line, "Texto", 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI name = UiFactory.Label(text, title, TextSize.Body, ink, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI where = UiFactory.Label(text, detail, TextSize.Note, muted);
            where.textWrappingMode = TextWrappingModes.NoWrap;
            where.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI amount = UiFactory.Label(line, pay, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
            KeepWhole(amount);

            Image touch = line.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = line.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            return line;
        }

        // ─── Clasificado con foto ───

        /// <summary>
        /// Un clasificado de diario (un aviso, una persona): la foto a la izquierda y dos líneas a la
        /// derecha, nada más (regla de forma 3): qué es y cuánto cuesta. Con <paramref name="tag"/>,
        /// una palabra al lado del monto ("te alcanza", "no te alcanza") en verde o rojo según
        /// <paramref name="tone"/>. El resto se ve al tocarlo.
        /// </summary>
        public static RectTransform PhotoCard(Transform parent, Texture? picture, string title, string? value, string? tag = null, RowTone tone = RowTone.Normal, UnityAction? onClick = null)
        {
            RectTransform card = Stack(parent, "Clasificado", 0);
            Rule(card);

            RectTransform line = Line(card, "Foto y texto");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 20, 20);
            layout.spacing = 32;

            RectTransform frame = Stack(line, "Marco de la foto", 0);
            LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
            frameSize.minWidth = frameSize.preferredWidth = CardPhotoWidth;
            Photo(frame, picture, false, CardPhotoHeight);

            RectTransform text = Stack(line, "Texto", 10);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI name = UiFactory.Label(text, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform second = Line(text, "Monto");
            if (!string.IsNullOrEmpty(value))
            {
                TextMeshProUGUI amount = UiFactory.Label(second, value!, TextSize.Emphasis, Theme.Ink, FontStyles.Bold, Face.Mono);
                KeepWhole(amount);
            }

            if (!string.IsNullOrEmpty(tag))
            {
                Color ink = tone switch
                {
                    RowTone.Good => Theme.Good,
                    RowTone.Bad => Theme.Bad,
                    _ => Theme.MutedInk,
                };
                TextMeshProUGUI word = UiFactory.Label(second, tag!, TextSize.Note, ink, FontStyles.Normal, Face.Mono);
                word.textWrappingMode = TextWrappingModes.NoWrap;
                word.overflowMode = TextOverflowModes.Ellipsis;
                word.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (onClick != null)
            {
                Image touch = card.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }

            return card;
        }

        // ─── Personas ───

        /// <summary>
        /// La foto carnet de una persona (Isaias, 29-11-2026): su busto sobre un fondo liso, en
        /// proporción 3 por 4, chica. Sirve igual para tu mamá que para alguien que viste una vez.
        /// Con <paramref name="past"/> va en blanco y negro (quien ya murió).
        /// </summary>
        public static RawImage Carnet(Transform parent, Texture? picture, int width, bool past = false, string? seal = null)
        {
            RectTransform frame = Stack(parent, "Foto carnet", 0);
            LayoutElement size = frame.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.flexibleWidth = 0;
            RawImage photo = Photo(frame, picture, past, width * 4 / 3);
            if (!string.IsNullOrEmpty(seal))
            {
                Seal(frame, seal!, width * 0.46f);
            }

            return photo;
        }

        /// <summary>
        /// El sello redondo en la esquina de abajo a la derecha de una foto carnet (D15-3g, opción B
        /// aprobada por Isaias el 02-12-2026): el ícono de su trabajo, como un pin en la ropa, sobre
        /// el fondo del modo (oscuro o claro). Lo que significa va escrito al lado de la foto.
        /// </summary>
        public static RectTransform Seal(Transform frame, string emoji, float size)
        {
            RectTransform seal = UiFactory.Child(frame, "Sello del trabajo");
            seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            seal.anchorMin = seal.anchorMax = new Vector2(1f, 0f);
            seal.pivot = new Vector2(1f, 0f);
            seal.anchoredPosition = new Vector2(size * 0.12f, -size * 0.12f);
            seal.sizeDelta = new Vector2(size, size);
            Image edge = seal.gameObject.AddComponent<Image>();
            edge.sprite = Icons.Get(Icons.Disc);
            edge.color = Theme.CarnetSealEdge;
            edge.raycastTarget = false;

            RectTransform back = UiFactory.Child(seal, "Fondo del sello");
            UiFactory.Stretch(back);
            float rim = Mathf.Max(3f, size * 0.07f);
            back.offsetMin = new Vector2(rim, rim);
            back.offsetMax = new Vector2(-rim, -rim);
            Image fill = back.gameObject.AddComponent<Image>();
            fill.sprite = Icons.Get(Icons.Disc);
            fill.color = Theme.CarnetSeal;
            fill.raycastTarget = false;

            RawImage icon = EmojiIcon(seal, emoji, size * 0.6f);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            return seal;
        }

        /// <summary>
        /// El ícono de tu pega o tu carrera con su nombre al lado, en letra de máquina chica (D15-3g):
        /// va arriba de Trabajo y de Estudios. El ícono nunca va solo.
        /// </summary>
        public static RectTransform IconLine(Transform parent, string emoji, string text)
        {
            RectTransform line = Line(parent, "Icono y nombre");
            HorizontalLayoutGroup layout = line.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.MiddleLeft;
            EmojiIcon(line, emoji, 48f);
            TextMeshProUGUI label = UiFactory.Label(line, text.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return line;
        }

        /// <summary>
        /// Una persona en una lista: línea fina arriba, su foto carnet chica, su nombre, una línea
        /// con qué es tuyo y cómo están, y la barra fina de lo unidos que son. Dos líneas de texto,
        /// nada más (regla de forma 3): el resto se ve al tocarla.
        /// </summary>
        /// <param name="closeness">De 0 a 1, lo largo de la barra; negativo para no mostrarla.</param>
        /// <param name="seal">El ícono de su trabajo para el sello de la foto (D15-3g); null sin sello.</param>
        /// <param name="trend">Cómo va la relación desde el mes pasado (idea 28): 1 mejora, -1 empeora, 0 igual; null sin flecha.</param>
        /// <param name="trendWord">La palabra de la flecha ("mejora"), que siempre va con ella.</param>
        public static RectTransform PersonRow(Transform parent, Texture? picture, bool past, string name, string line, float closeness, RowTone tone, UnityAction? onClick, string? seal = null,
            int? trend = null, string trendWord = "")
        {
            RectTransform row = Stack(parent, "Persona", 0);
            Rule(row);
            RectTransform body = Line(row, "Foto y texto");
            HorizontalLayoutGroup layout = body.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 20, 20);
            layout.spacing = 32;
            Carnet(body, picture, CarnetRowWidth, past, seal);

            RectTransform text = Stack(body, "Texto", 10);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform head = Line(text, "Nombre y flecha");
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI title = UiFactory.Label(head, name, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (trend.HasValue && trendWord.Length > 0)
            {
                // Cómo va la relación (idea 28): la flecha y su palabra, como la moral de un jugador.
                Color ink = trend.Value > 0 ? Theme.Good : trend.Value < 0 ? Theme.Bad : Theme.MutedInk;
                if (trend.Value != 0)
                {
                    Arrow(head, trend.Value > 0, ink, TrendArrowSize);
                }

                TextMeshProUGUI word = UiFactory.Label(head, trendWord, TextSize.Note, ink, FontStyles.Normal, Face.Mono);
                KeepWhole(word);
            }

            if (line.Length > 0)
            {
                TextMeshProUGUI second = UiFactory.Label(text, line, TextSize.Note, Theme.MutedInk);
                second.textWrappingMode = TextWrappingModes.NoWrap;
                second.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (closeness >= 0f)
            {
                Meter(text, closeness, tone);
            }

            if (onClick != null)
            {
                TextMeshProUGUI arrow = UiFactory.Label(body, "›", TextSize.Title, Theme.FadedInk);
                KeepWhole(arrow);
                Image touch = row.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }

            return row;
        }

        /// <summary>
        /// La cabeza de la ficha de una persona: su foto carnet y, al lado, su nombre en letra de
        /// titular, una línea en letra de máquina (qué es tuyo, su edad, dónde vive) y la barra de
        /// lo unidos que son con su palabra.
        /// </summary>
        /// <param name="closeness">De 0 a 1, lo largo de la barra; negativo para no mostrarla.</param>
        /// <param name="seal">El ícono de su trabajo para el sello de la foto (D15-3g); null sin sello.</param>
        public static RectTransform PersonHead(Transform parent, Texture? picture, bool past, string name, string line, string feeling, float closeness, RowTone tone, string? seal = null)
        {
            RectTransform head = Line(parent, "Quien es");
            head.GetComponent<HorizontalLayoutGroup>().spacing = 36;
            Carnet(head, picture, CarnetHeadWidth, past, seal);

            RectTransform text = Stack(head, "Texto", 12);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, name, TextSize.Title, Theme.Ink, FontStyles.UpperCase, Face.Title);
            UiFactory.Label(text, line, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            if (closeness >= 0f)
            {
                Meter(text, closeness, tone);
            }

            if (feeling.Length > 0)
            {
                Color ink = tone == RowTone.Good ? Theme.Good : tone == RowTone.Bad ? Theme.Bad : Theme.Ink;
                UiFactory.Label(text, feeling, TextSize.Note, ink, FontStyles.Bold);
            }

            return head;
        }

        /// <summary>
        /// Una barra recta y fina: verde lo bueno, rojo lo malo, tinta lo del medio. Va siempre con
        /// su palabra al lado o abajo (el color nunca va solo).
        /// </summary>
        /// <param name="fraction">De 0 a 1, cuánto se llena.</param>
        public static RectTransform Meter(Transform parent, float fraction, RowTone tone)
        {
            RectTransform bar = UiFactory.Child(parent, "Barra");
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = Theme.Rule;
            back.raycastTarget = false;
            LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = MeterHeight;
            RectTransform fill = UiFactory.Child(bar, "Relleno");
            UiFactory.Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            Image color = fill.gameObject.AddComponent<Image>();
            color.color = tone == RowTone.Good ? Theme.Good : tone == RowTone.Bad ? Theme.Bad : Theme.Ink;
            color.raycastTarget = false;
            fill.gameObject.SetActive(fraction > 0f);
            return bar;
        }

        /// <summary>Alto de la barra de Tu casa (D7b-3a) y lado del cuadrito de color de sus palabras.</summary>
        private const int EquityHeight = 22;

        private const int EquitySwatch = 22;

        /// <summary>
        /// Lo tuyo y lo del banco (D7b-3a, idea 1 de la sección Casa): una barra gruesa con tu parte de la
        /// casa en amarillo (lo tuyo) y la del banco en gris, que crece una vez al abrir (se puede apagar,
        /// Moves). Abajo, las dos partes en palabras con su cuadrito (el color nunca va solo).
        /// </summary>
        /// <param name="mine">De 0 a 1, la parte que es tuya.</param>
        public static RectTransform Equity(Transform parent, float mine, string mineLabel, string bankLabel)
        {
            RectTransform column = Stack(parent, "Lo tuyo y lo del banco", 10);
            RectTransform bar = UiFactory.Child(column, "Barra");
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = Theme.EquityBank;
            back.raycastTarget = false;
            LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = EquityHeight;
            RectTransform fill = UiFactory.Child(bar, "Tuyo");
            UiFactory.Stretch(fill);
            Image color = fill.gameObject.AddComponent<Image>();
            color.color = Theme.Accent;
            color.raycastTarget = false;
            float target = Mathf.Clamp01(mine);
            fill.gameObject.SetActive(target > 0f);
            Moves.Run(fill.gameObject, 0.9f, t => fill.anchorMax = new Vector2(target * t, 1f), 0.2f);
            EquityWord(column, Theme.Accent, mineLabel);
            EquityWord(column, Theme.EquityBank, bankLabel);
            return column;
        }

        private static void EquityWord(Transform parent, Color swatch, string text)
        {
            RectTransform line = Line(parent, "Parte");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            RectTransform square = UiFactory.Child(line, "Cuadrito");
            Image fill = square.gameObject.AddComponent<Image>();
            fill.color = swatch;
            fill.raycastTarget = false;
            LayoutElement squareSize = square.gameObject.AddComponent<LayoutElement>();
            squareSize.minWidth = squareSize.preferredWidth = squareSize.minHeight = squareSize.preferredHeight = EquitySwatch;
            UiFactory.Label(line, text, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
        }

        /// <summary>
        /// Algo que se mide, en una fila (un ramo y cuánto lo dominas): línea fina arriba, el nombre
        /// con su valor en letra de máquina a la derecha (tu promedio), abajo una línea apagada (lo
        /// que pasan ahora) con la palabra de la barra a la derecha, y la barra fina.
        /// </summary>
        /// <param name="fraction">De 0 a 1, lo largo de la barra.</param>
        public static RectTransform MeterRow(Transform parent, string title, string? value, string note, string meterWord, float fraction, RowTone tone, UnityAction? onClick)
        {
            RectTransform row = Stack(parent, "Fila con barra", 0);
            Rule(row);
            RectTransform body = Stack(row, "Contenido", 10);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 24, 24);

            RectTransform first = Line(body, "Nombre y valor");
            TextMeshProUGUI name = UiFactory.Label(first, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            if (!string.IsNullOrEmpty(value))
            {
                TextMeshProUGUI amount = UiFactory.Label(first, value!, TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
                amount.alignment = TextAlignmentOptions.Right;
                KeepWhole(amount);
            }

            RectTransform second = Line(body, "Nota y palabra");
            TextMeshProUGUI text = UiFactory.Label(second, note, TextSize.Note, Theme.MutedInk);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (meterWord.Length > 0)
            {
                Color ink = tone == RowTone.Good ? Theme.Good : tone == RowTone.Bad ? Theme.Bad : Theme.MutedInk;
                TextMeshProUGUI word = UiFactory.Label(second, meterWord, TextSize.Note, ink, FontStyles.Normal, Face.Mono);
                word.alignment = TextAlignmentOptions.Right;
                KeepWhole(word);
            }

            Meter(body, fraction, tone);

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

        /// <summary>
        /// La raya amarilla a la izquierda de una fila: "aquí vas tú" (el semestre que cursas). El
        /// amarillo es lo tuyo; la fila dice además con palabras qué es.
        /// </summary>
        public static void MarkYours(RectTransform row)
        {
            RectTransform mark = UiFactory.Child(row, "Aqui vas");
            mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            mark.anchorMin = new Vector2(0f, 0f);
            mark.anchorMax = new Vector2(0f, 1f);
            mark.pivot = new Vector2(1f, 0.5f);
            mark.anchoredPosition = new Vector2(-YoursGap, 0f);
            mark.sizeDelta = new Vector2(TabLine, 0f);
            Image color = mark.gameObject.AddComponent<Image>();
            color.color = Theme.YoursInk;
            color.raycastTarget = false;
        }

        /// <summary>Apaga una fila que todavía no llega (los semestres que faltan): se lee, pero no llama la vista.</summary>
        public static void Dim(RectTransform row)
        {
            row.gameObject.AddComponent<CanvasGroup>().alpha = DisabledAlpha;
        }

        // ─── Cuaderno ───

        /// <summary>
        /// Una hoja de tu cuaderno (D15-3b, Isaias eligió "tu cuaderno" el 29-11-2026): papel
        /// beige oscuro con líneas finas y, arriba, una línea chica en letra de máquina (de qué es
        /// la hoja). Lo de adentro va con <see cref="Handwriting"/> y <see cref="NotebookOption"/>.
        /// </summary>
        public static RectTransform Notebook(Transform parent, string kicker)
        {
            RectTransform sheet = Stack(parent, "Hoja de cuaderno", 10);
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 30, 40);
            Image paper = sheet.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;

            RectTransform lines = UiFactory.Child(sheet, "Lineas");
            lines.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(lines);
            Image ruled = lines.gameObject.AddComponent<Image>();
            ruled.sprite = Ruled;
            ruled.type = Image.Type.Tiled;
            ruled.color = Theme.NotebookLine;
            ruled.raycastTarget = false;

            if (kicker.Length > 0)
            {
                UiFactory.Label(sheet, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            }

            return sheet;
        }

        /// <summary>Una línea escrita a mano en el cuaderno, con la tinta que se pida (la tuya, la de quien te ayuda, el rojo o el verde de la corrección).</summary>
        public static TextMeshProUGUI Handwriting(Transform parent, string text, Color ink, int size = TextSize.Handwriting)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, ink, FontStyles.Normal, Face.Hand);
            label.richText = true;
            return label;
        }

        /// <summary>
        /// Una línea impresa en la hoja del cuaderno (la pregunta, como una guía del colegio). Lo impreso
        /// se lee fácil en cualquier celular; la mano queda solo para lo que se anota encima.
        /// </summary>
        public static TextMeshProUGUI Printed(Transform parent, string text, Color ink, int size = TextSize.NotebookQuestion, FontStyles style = FontStyles.Bold)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, ink, style, Face.Body);
            label.richText = true;
            return label;
        }

        /// <summary>
        /// Una alternativa impresa en el cuaderno ("b)  3/4"): la fila entera se toca y es
        /// tan alta como un botón. Después de responder se marca con <see cref="MarkNotebookOption"/>.
        /// </summary>
        public static UnityEngine.UI.Button NotebookOption(Transform parent, string letter, string text, UnityAction onClick)
        {
            RectTransform row = Line(parent, "Alternativa " + letter);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleLeft;
            row.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);

            TextMeshProUGUI mark = Printed(row, letter + ")", Theme.PaperMutedInk, TextSize.NotebookOption, FontStyles.Bold);
            KeepWhole(mark);
            TextMeshProUGUI answer = Printed(row, text, Theme.PaperInk, TextSize.NotebookOption, FontStyles.Normal);
            answer.name = NotebookAnswer;
            answer.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return button;
        }

        /// <summary>
        /// Marca una alternativa después de responder, como se corrige un cuaderno (las marcas y la nota
        /// del lado van a mano, encima de lo impreso): la que elegiste
        /// va subrayada; si estaba mal, tachada en rojo; la correcta, en verde. <paramref name="note"/>
        /// se escribe al lado ("bien", "era esta"), para que el color nunca vaya solo.
        /// </summary>
        public static void MarkNotebookOption(UnityEngine.UI.Button option, bool chosen, bool correct, string? note)
        {
            option.interactable = false;
            Transform? found = option.transform.Find(NotebookAnswer);
            if (found == null || !found.TryGetComponent(out TextMeshProUGUI answer))
            {
                return;
            }

            if (correct)
            {
                answer.color = Theme.GoodPaperInk;
            }
            else if (chosen)
            {
                answer.color = Theme.BadPaperInk;
                answer.fontStyle |= FontStyles.Strikethrough;
            }

            if (chosen)
            {
                answer.fontStyle |= FontStyles.Underline;
            }

            if (!string.IsNullOrEmpty(note))
            {
                TextMeshProUGUI side = Handwriting(option.transform, note!, correct ? Theme.GoodPaperInk : Theme.BadPaperInk);
                KeepWhole(side);
            }
        }

        // ─── Partes de una pantalla ───

        /// <summary>
        /// El título chico de una parte de la pantalla ("QUÉ PUEDEN HACER"), en letra de máquina
        /// apagada, con un valor a la derecha si hace falta (cuántos hay).
        /// </summary>
        public static RectTransform Section(Transform parent, string title, string? value = null)
        {
            RectTransform line = Line(parent, "Titulo de parte");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 16, 0);
            TextMeshProUGUI name = UiFactory.Label(line, title, TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (!string.IsNullOrEmpty(value))
            {
                TextMeshProUGUI amount = UiFactory.Label(line, value!, TextSize.Note, Theme.Ink, FontStyles.Bold, Face.Mono);
                amount.alignment = TextAlignmentOptions.Right;
                KeepWhole(amount);
            }

            return line;
        }

        // ─── Algo que puedes hacer ───

        /// <summary>
        /// Algo que puedes hacer, en una fila (Isaias, 29-11-2026: "me encanta"): línea fina arriba,
        /// el nombre a la izquierda, lo que cuesta en letra de máquina a la derecha (tardes y plata)
        /// y abajo por qué tiene sentido y lo que trae, en verde lo bueno y en rojo lo malo. Si no
        /// se puede hacer, se ve apagada y no se toca.
        /// </summary>
        public static RectTransform ActionRow(Transform parent, string title, string cost, string? note, IEnumerable<(string Text, bool Good)> gives, bool enabled, UnityAction onClick) =>
            ActionRow(parent, title, cost, note, gives, enabled, onClick, 0);

        /// <summary>
        /// La fila de una acción con su costo en tiempo libre (12-12-2026): en vez del texto, la
        /// ficha rosa con el reloj y cuántos gasta, para que se entienda sin leer.
        /// </summary>
        public static RectTransform ActionRow(Transform parent, string title, string cost, string? note, IEnumerable<(string Text, bool Good)> gives, bool enabled, UnityAction onClick, int freeTime)
        {
            RectTransform row = Stack(parent, "Accion", 0);
            Rule(row);
            RectTransform body = Stack(row, "Contenido", 8);
            body.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 24, 24);

            RectTransform line = Line(body, "Nombre y costo");
            TextMeshProUGUI name = UiFactory.Label(line, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (freeTime > 0)
            {
                FreeTimeChip(line, freeTime.ToString(), filled: enabled);
            }
            else if (cost.Length > 0)
            {
                TextMeshProUGUI price = UiFactory.Label(line, cost, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
                price.alignment = TextAlignmentOptions.Right;
                KeepWhole(price);
            }

            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(body, note!, TextSize.Note, Theme.MutedInk);
            }

            Changes(body, gives);

            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.interactable = enabled;
            button.onClick.AddListener(onClick);
            if (!enabled)
            {
                row.gameObject.AddComponent<CanvasGroup>().alpha = DisabledAlpha;
            }

            return row;
        }

        /// <summary>
        /// Lo que trae o lo que cambió, en una sola línea separada por puntos: verde lo bueno y rojo
        /// lo malo. Cada cosa dice con palabras qué es (el color nunca va solo). Null si no hay nada.
        /// </summary>
        public static TextMeshProUGUI? Changes(Transform parent, IEnumerable<(string Text, bool Good)> changes)
        {
            string good = ColorUtility.ToHtmlStringRGB(Theme.Good);
            string bad = ColorUtility.ToHtmlStringRGB(Theme.Bad);
            var parts = new List<string>();
            foreach ((string text, bool isGood) in changes)
            {
                parts.Add("<color=#" + (isGood ? good : bad) + ">" + text + "</color>");
            }

            if (parts.Count == 0)
            {
                return null;
            }

            TextMeshProUGUI label = UiFactory.Label(parent, string.Join("  ·  ", parts), TextSize.Note, Theme.MutedInk, FontStyles.Bold);
            label.richText = true;
            return label;
        }

        // ─── Pestañas ───

        /// <summary>
        /// Una boleta o un papel de verdad (D15-3h: la boleta del mes, tu liquidación): papel beige
        /// con su título, una línea por movimiento (nombre a la izquierda, monto a la derecha, en
        /// verde lo que entra y en rojo lo que sale, siempre con su signo), el total abajo y, si
        /// hay, una frase a mano. Una línea con <c>OnClick</c> se toca y lleva "›". Devuelve el papel,
        /// para ponerle encima su timbre con <see cref="ReceiptStamp"/>.
        /// </summary>
        public static RectTransform Receipt(Transform parent, string title, string? heading,
            IEnumerable<(string Text, string Amount, bool Income, UnityAction? OnClick)> lines,
            (string Text, string Amount, bool Income)? total, string? hand)
        {
            RectTransform card = UiFactory.Child(parent, "Boleta");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 26, 28);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            UiFactory.Label(card, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            if (!string.IsNullOrEmpty(heading))
            {
                UiFactory.Label(card, heading!, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            }

            foreach ((string text, string amount, bool income, UnityAction? onClick) in lines)
            {
                RectTransform line = PaperLine(card, onClick == null ? text : text + " ›", amount, income ? Theme.GoodPaperInk : Theme.KeyInk, FontStyles.Normal);
                if (onClick != null)
                {
                    Image touch = line.gameObject.AddComponent<Image>();
                    touch.color = Color.clear;
                    UnityEngine.UI.Button button = line.gameObject.AddComponent<UnityEngine.UI.Button>();
                    button.targetGraphic = touch;
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(onClick);
                    line.gameObject.AddComponent<LayoutElement>().minHeight = TouchHeight;
                }

                RectTransform rule = UiFactory.Child(card, "Corte");
                Image cut = rule.gameObject.AddComponent<Image>();
                cut.color = Theme.PaperRule;
                cut.raycastTarget = false;
                rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
            }

            if (total != null)
            {
                PaperLine(card, total.Value.Text, total.Value.Amount, total.Value.Income ? Theme.GoodPaperInk : Theme.KeyInk, FontStyles.Bold);
            }

            if (!string.IsNullOrEmpty(hand))
            {
                // Lo más importante del papel, con la letra a mano del jugador (una frase corta).
                UiFactory.Label(card, hand!, TextSize.Handwriting, Theme.PaperInk, FontStyles.Normal, Face.Hand);
            }

            return card;
        }

        /// <summary>
        /// El acta (D8-3b, idea 4 de la invalidez): un papel con su encabezado y lo que quedó escrito,
        /// con letra de máquina (la letra mono, impresa y legible), una línea por cosa dicha, y abajo
        /// quién estaba. Así el jugador ve cómo sus palabras se volvieron un papel que otros leen.
        /// </summary>
        public static RectTransform Record(Transform parent, string title, IEnumerable<string> lines, string note)
        {
            RectTransform card = UiFactory.Child(parent, "Acta");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 26, 28);
            layout.spacing = 12;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            UiFactory.Label(card, title, TextSize.Note, Theme.PaperInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            RectTransform rule = UiFactory.Child(card, "Corte");
            Image cut = rule.gameObject.AddComponent<Image>();
            cut.color = Theme.PaperRule;
            cut.raycastTarget = false;
            rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
            foreach (string line in lines)
            {
                UiFactory.Label(card, line, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Mono);
            }

            if (note.Length > 0)
            {
                UiFactory.Label(card, note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            return card;
        }

        /// <summary>Alto mínimo de una línea de papel que se toca (el tamaño de un botón).</summary>
        private const int TouchHeight = 88;

        // ─── Tu firma (idea 34) ───

        /// <summary>
        /// La línea de la firma al pie de un papel (idea 34): tu firma en tinta azul (los trazos que
        /// dibujaste o, si tocaste "Firmar", tu nombre escrito a mano) sobre una raya y la palabra
        /// "Firma" debajo, en letra de máquina.
        /// </summary>
        public static RectTransform SignatureLine(Transform paper, IReadOnlyList<IReadOnlyList<(float X, float Y)>> strokes, string name, string label)
        {
            RectTransform block = Stack(paper, "Firma", 4);
            block.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, SignatureMargin, 18, 0);
            if (strokes.Count > 0)
            {
                RectTransform box = UiFactory.Child(block, "Trazos");
                box.gameObject.AddComponent<LayoutElement>().preferredHeight = SignatureHeight;
                box.gameObject.AddComponent<CanvasRenderer>();
                SignatureInk ink = box.gameObject.AddComponent<SignatureInk>();
                ink.color = Theme.SignatureInk;
                ink.raycastTarget = false;
                ink.Set(strokes);
            }
            else
            {
                Handwriting(block, name, Theme.SignatureInk);
            }

            RuleOf(block, Theme.PaperRule, 2);
            UiFactory.Label(block, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            return block;
        }

        /// <summary>
        /// El recuadro para trazar tu firma con el dedo (idea 34): un papel con una raya donde se firma.
        /// Se traza sin apuro y se puede borrar; siempre hay al lado un botón "Firmar" como otra forma.
        /// </summary>
        public static SignatureInk SignaturePad(Transform parent)
        {
            RectTransform box = UiFactory.Child(parent, "Recuadro para firmar");
            Image paper = box.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            LayoutElement size = box.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = SignaturePadHeight;

            RectTransform line = UiFactory.Child(box, "Raya");
            line.anchorMin = new Vector2(0.08f, 0.25f);
            line.anchorMax = new Vector2(0.92f, 0.25f);
            line.sizeDelta = new Vector2(0f, 2f);
            Image rule = line.gameObject.AddComponent<Image>();
            rule.color = Theme.PaperRule;
            rule.raycastTarget = false;

            RectTransform area = UiFactory.Child(box, "Trazos");
            UiFactory.Stretch(area);
            area.gameObject.AddComponent<CanvasRenderer>();
            SignatureInk ink = area.gameObject.AddComponent<SignatureInk>();
            ink.color = Theme.SignatureInk;
            ink.Drawable = true;
            return ink;
        }

        /// <summary>Alto de la firma al pie de un papel.</summary>
        private const int SignatureHeight = 110;

        /// <summary>Lo que la firma deja libre a la derecha del papel (donde va el timbre).</summary>
        private const int SignatureMargin = 260;

        /// <summary>Alto del recuadro para firmar: grande, para trazar sin apuro.</summary>
        private const int SignaturePadHeight = 320;

        private static RectTransform PaperLine(Transform parent, string text, string amount, Color amountInk, FontStyles style)
        {
            RectTransform line = Line(parent, "Linea del papel");
            TextMeshProUGUI label = UiFactory.Label(line, text, TextSize.Body, Theme.PaperInk, style);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI value = UiFactory.Label(line, amount, TextSize.Note, amountInk, FontStyles.Bold, Face.Mono);
            value.alignment = TextAlignmentOptions.Right;
            KeepWhole(value);
            return line;
        }

        /// <summary>
        /// El timbre de un papel ("Pagada", "Atrasada", "Contratado"): arriba a la derecha, junto al título
        /// (ahí no tapa ningún monto), girado,
        /// con la palabra escrita (el color nunca va solo). Rojo si es malo, verde oscuro si no.
        /// </summary>
        /// <param name="clearTitle">Si el título del papel (su primer texto) deja libre la esquina del timbre: si es largo, baja a otra línea en vez de quedar tapado.</param>
        /// <param name="ink">Otro color para el timbre, si no es bueno ni malo (por ejemplo, un pago en espera).</param>
        public static RectTransform ReceiptStamp(RectTransform receipt, string text, bool bad, bool clearTitle = false, Color? ink = null)
        {
            TextMeshProUGUI? title = clearTitle ? receipt.GetComponentInChildren<TextMeshProUGUI>() : null;
            if (title != null)
            {
                title.margin = new Vector4(0f, 0f, StampRoom, 0f);
            }

            return Stamp(receipt, text, new Vector2(1f, 1f), new Vector2(-28f, 18f), ink ?? (bad ? Theme.KeyInk : Theme.GoodPaperInk), Theme.Paper, Face.Mono);
        }

        /// <summary>Lo que deja libre el título de un papel a la derecha, para su timbre.</summary>
        private const float StampRoom = 300f;

        /// <summary>
        /// Tu plata en el tiempo (D15-3h): una línea con el cierre de cada mes, el primero y el
        /// último escritos debajo, y el mes en que más bajó marcado con un cuadrado rojo y su
        /// causa en palabras. Devuelve la línea, para dibujarla de izquierda a derecha al entrar.
        /// </summary>
        public static LineGraph Graph(Transform parent, IReadOnlyList<double> heights, int marked, string first, string last, string? note)
        {
            RectTransform column = Stack(parent, "Linea de tu plata", 8);
            RectTransform area = UiFactory.Child(column, "Linea");
            area.gameObject.AddComponent<LayoutElement>().preferredHeight = GraphHeight;
            area.gameObject.AddComponent<CanvasRenderer>();
            LineGraph graph = area.gameObject.AddComponent<LineGraph>();
            graph.color = Theme.Good;
            graph.raycastTarget = false;
            graph.Set(heights, marked, Theme.Bad);

            RectTransform ends = Line(column, "Meses");
            TextMeshProUGUI left = UiFactory.Label(ends, first, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            left.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI right = UiFactory.Label(ends, last, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            right.alignment = TextAlignmentOptions.Right;
            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(column, note!, TextSize.Note, Theme.MutedInk);
            }

            return graph;
        }

        /// <summary>Alto de la línea de tu plata.</summary>
        private const int GraphHeight = 170;

        // ─── Tu presupuesto ───

        /// <summary>
        /// El anillo de tu sueldo (D15-3h2): a la izquierda el aro partido en tramos con un número
        /// grande al centro (cuánto te queda) y a la derecha la leyenda, un cuadrado del color de
        /// cada tramo con su nombre y su porcentaje escritos. Devuelve el aro, para llenarlo al entrar.
        /// </summary>
        public static RingGraph Ring(Transform parent, IReadOnlyList<(float Share, Color Tint, string Label)> slices, string center, string under)
        {
            RectTransform line = Line(parent, "Anillo del sueldo");
            line.GetComponent<HorizontalLayoutGroup>().spacing = 40;

            RectTransform area = UiFactory.Child(line, "Anillo");
            LayoutElement size = area.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = RingSize;
            size.minHeight = size.preferredHeight = RingSize;
            area.gameObject.AddComponent<CanvasRenderer>();
            RingGraph ring = area.gameObject.AddComponent<RingGraph>();
            ring.raycastTarget = false;
            var parts = new List<(float, Color)>();
            foreach ((float share, Color tint, string _) in slices)
            {
                parts.Add((share, tint));
            }

            ring.Set(parts);

            RectTransform middle = Stack(area, "Centro", 0);
            UiFactory.Stretch(middle);
            middle.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            TextMeshProUGUI number = UiFactory.Label(middle, center, TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Mono);
            number.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI word = UiFactory.Label(middle, under, TextSize.Note, Theme.MutedInk);
            word.alignment = TextAlignmentOptions.Center;

            RectTransform legend = Stack(line, "Leyenda", 10);
            legend.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            foreach ((float _, Color tint, string label) in slices)
            {
                RectTransform entry = Line(legend, "Tramo");
                entry.GetComponent<HorizontalLayoutGroup>().spacing = 16;
                RectTransform square = UiFactory.Child(entry, "Color");
                LayoutElement side = square.gameObject.AddComponent<LayoutElement>();
                side.minWidth = side.preferredWidth = side.minHeight = side.preferredHeight = LegendSquare;
                Image fill = square.gameObject.AddComponent<Image>();
                fill.color = tint;
                fill.raycastTarget = false;
                UiFactory.Label(entry, label, TextSize.Note, Theme.Ink).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return ring;
        }

        /// <summary>Lado del anillo de tu sueldo.</summary>
        private const int RingSize = 330;

        /// <summary>Lado del cuadrado de color de la leyenda del anillo.</summary>
        private const int LegendSquare = 26;

        /// <summary>
        /// Un gasto de tu presupuesto en una fila (D15-3h2): su ícono, su nombre con lo que elegiste,
        /// en verde con "+" lo que te da y en rojo con "−" lo que te quita, una nota (hace cuánto vives
        /// así) y, en amarillo, el cambio que ya pediste. A la derecha lo que pagas. Aquí no se cambia
        /// nada: con <paramref name="onClick"/> la fila entera se toca y abre su decisión.
        /// </summary>
        public static RectTransform ChoiceRow(Transform parent, string emoji, string title, string value, IEnumerable<string> gains, IEnumerable<string> losses,
            string? note, string? pending, UnityAction? onClick)
        {
            RectTransform row = Stack(parent, "Gasto", 0);
            Rule(row);
            RectTransform line = Line(row, "Linea");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 24, 24);
            line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            if (emoji.Length > 0)
            {
                IconTile(line, emoji, ChoiceIcon, Theme.BudgetIconTile);
            }

            RectTransform body = Stack(line, "Contenido", 4);
            body.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(body, title, TextSize.Body, Theme.Ink);
            foreach (string gain in gains)
            {
                UiFactory.Label(body, "+ " + gain, TextSize.Note, Theme.Good);
            }

            foreach (string loss in losses)
            {
                UiFactory.Label(body, "− " + loss, TextSize.Note, Theme.Bad);
            }

            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(body, note!, TextSize.Note, Theme.FadedInk);
            }

            if (!string.IsNullOrEmpty(pending))
            {
                UiFactory.Label(body, pending!, TextSize.Note, Theme.YoursInk, FontStyles.Bold);
            }

            TextMeshProUGUI amount = UiFactory.Label(line, onClick == null ? value : value + " ›", TextSize.Body, Theme.Ink, FontStyles.Normal, Face.Mono);
            amount.alignment = TextAlignmentOptions.Right;
            KeepWhole(amount);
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

        /// <summary>Lado del cuadro del ícono de un gasto.</summary>
        private const int ChoiceIcon = 84;

        /// <summary>Lado del dibujo de una opción en papel (las cajas de la vuelta).</summary>
        private const int OptionIcon = 64;

        /// <summary>
        /// Una opción de un gasto como ficha completa en papel (D15-3h2, la hoja de decisión): su
        /// nombre y su precio, una etiqueta si es la que tienes o la que ya pediste, lo que ganas
        /// (verde, "+") y lo que pierdes (rojo, "−") y, si se puede elegir, su botón amarillo.
        /// Devuelve el papel.
        /// </summary>
        public static RectTransform OptionCard(Transform parent, string title, string price, string? tag, IEnumerable<string> gains, IEnumerable<string> losses,
            string? button, UnityAction? onClick, string? icon = null, string? note = null)
        {
            RectTransform card = UiFactory.Child(parent, "Opcion en papel");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 26, 28);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            if (!string.IsNullOrEmpty(tag))
            {
                UiFactory.Label(card, tag!, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            }

            RectTransform head = Line(card, "Nombre y precio");
            if (!string.IsNullOrEmpty(icon))
            {
                // El dibujo de la opción (la vuelta en micro: 🚌), solo acompaña: el nombre va escrito al lado.
                EmojiIcon(head, icon!, OptionIcon);
            }

            TextMeshProUGUI name = UiFactory.Label(head, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI cost = UiFactory.Label(head, price, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            cost.alignment = TextAlignmentOptions.Right;
            KeepWhole(cost);

            if (!string.IsNullOrEmpty(note))
            {
                // Qué pasa si la eliges, en una frase ("Con al menos un cuidado, ganas").
                UiFactory.Label(card, note!, TextSize.Body, Theme.PaperInk);
            }

            foreach (string gain in gains)
            {
                UiFactory.Label(card, "+ " + gain, TextSize.Body, Theme.GoodPaperInk);
            }

            foreach (string loss in losses)
            {
                UiFactory.Label(card, "− " + loss, TextSize.Body, Theme.BadPaperInk);
            }

            if (button != null && onClick != null)
            {
                Button(card, button, ButtonKind.Primary, onClick);
            }

            return card;
        }

        /// <summary>
        /// Las pestañas de una lista, como las secciones de un diario ("Todos", "Pieza", "Depto"):
        /// la elegida en tinta entera con una raya amarilla abajo (lo que eliges es lo tuyo), las
        /// demás apagadas. Sirven para filtrar una lista larga (regla de forma 4).
        /// </summary>
        public static RectTransform Tabs(Transform parent, IReadOnlyList<string> labels, int selected, UnityAction<int> onPick)
        {
            RectTransform bar = Line(parent, "Pestañas");
            HorizontalLayoutGroup layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childForceExpandWidth = true;
            for (int i = 0; i < labels.Count; i++)
            {
                int index = i;
                bool on = i == selected;
                RectTransform tab = Stack(bar, labels[i], 10);
                tab.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 18, 0);
                LayoutElement tabSize = tab.gameObject.AddComponent<LayoutElement>();
                tabSize.minHeight = ButtonHeight;
                tabSize.preferredWidth = 1;
                tabSize.flexibleWidth = 1;
                Image touch = tab.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                UnityEngine.UI.Button button = tab.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => onPick(index));

                TextMeshProUGUI name = UiFactory.Label(tab, labels[i], TextSize.Note, on ? Theme.Ink : Theme.FadedInk, on ? FontStyles.Bold : FontStyles.Normal);
                name.alignment = TextAlignmentOptions.Center;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                RuleOf(tab, on ? Theme.YoursInk : Theme.Rule, on ? TabLine : ThinLine);
            }

            return bar;
        }

        // ─── La invalidez (D8-3b) ───

        /// <summary>
        /// Una línea de pasos, como cuando sigues un envío (D8-3b, idea 1 del tablero): un punto por
        /// paso unido por una raya, con su nombre y su mes debajo. El estado va con forma y palabra,
        /// no solo con color: ✓ listo (verde), ● ahora (amarillo y en negrita), ○ después (apagado).
        /// </summary>
        /// <param name="steps">Cada paso con su estado: 0 listo, 1 ahora, 2 después.</param>
        public static RectTransform Track(Transform parent, IReadOnlyList<(string Label, string Detail, int State)> steps)
        {
            RectTransform column = Stack(parent, "Pasos", 8);
            RectTransform line = UiFactory.Child(column, "Raya y puntos");
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = TrackDot;
            RectTransform rail = UiFactory.Child(line, "Raya");
            rail.anchorMin = new Vector2(0f, 0.5f);
            rail.anchorMax = new Vector2(1f, 0.5f);
            rail.sizeDelta = new Vector2(0f, TrackRail);
            Image railImage = rail.gameObject.AddComponent<Image>();
            railImage.color = Theme.PaperworkStepNext;
            railImage.raycastTarget = false;

            RectTransform labels = UiFactory.Child(column, "Nombres");
            HorizontalLayoutGroup row = labels.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            for (int i = 0; i < steps.Count; i++)
            {
                (string label, string detail, int state) = steps[i];
                Color tint = state == 0 ? Theme.PaperworkStepDone : state == 1 ? Theme.PaperworkStepNow : Theme.PaperworkStepNext;
                float x = steps.Count == 1 ? 0.5f : (i + 0.5f) / steps.Count;
                RectTransform dot = UiFactory.Child(line, "Punto");
                dot.anchorMin = dot.anchorMax = new Vector2(x, 0.5f);
                dot.sizeDelta = new Vector2(TrackDot, TrackDot);
                Image dotImage = dot.gameObject.AddComponent<Image>();
                dotImage.sprite = state == 1 ? Frame : Straight;
                dotImage.type = Image.Type.Sliced;
                dotImage.fillCenter = state != 1;
                dotImage.color = tint;
                dotImage.raycastTarget = false;

                RectTransform cell = Stack(labels, "Paso", 2);
                string mark = state == 0 ? "✓ " : state == 1 ? "● " : "○ ";
                Color ink = state == 2 ? Theme.FadedInk : state == 1 ? Theme.YoursInk : Theme.Ink;
                TextMeshProUGUI name = UiFactory.Label(cell, mark + label, TextSize.Note, ink, state == 1 ? FontStyles.Bold : FontStyles.Normal);
                name.alignment = TextAlignmentOptions.Center;
                TextMeshProUGUI when = UiFactory.Label(cell, detail, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                when.alignment = TextAlignmentOptions.Center;
            }

            return column;
        }

        /// <summary>Lado del punto de un paso y grosor de la raya que los une.</summary>
        private const int TrackDot = 34;

        private const int TrackRail = 4;

        /// <summary>
        /// La regla del porcentaje del dictamen (D8-3b, idea 5): una barra con los tramos de la ley
        /// (rechazada, parcial y total), sus cortes escritos debajo y una marca amarilla en tu
        /// porcentaje. Abajo, en palabras, el porcentaje y el grado (el color nunca va solo).
        /// </summary>
        /// <param name="percent">Tu pérdida de capacidad de trabajo, de 0 a 100; menos de 0 si no se sabe (sin marca).</param>
        public static RectTransform Scale(Transform parent, int percent, int partialFrom, int totalFrom, string partialCut, string totalCut, string label, string note)
        {
            RectTransform column = Stack(parent, "Regla del porcentaje", 10);
            RectTransform bar = UiFactory.Child(column, "Regla");
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = ScaleHeight;
            Zone(bar, 0f, partialFrom / 100f, Theme.ScaleRejected);
            Zone(bar, partialFrom / 100f, totalFrom / 100f, Theme.ScalePartial);
            Zone(bar, totalFrom / 100f, 1f, Theme.ScaleTotal);
            if (percent >= 0)
            {
                RectTransform mark = UiFactory.Child(bar, "Tu porcentaje");
                mark.anchorMin = new Vector2(Mathf.Clamp01(percent / 100f), -0.3f);
                mark.anchorMax = new Vector2(Mathf.Clamp01(percent / 100f), 1.3f);
                mark.sizeDelta = new Vector2(ScaleMarkWidth, 0f);
                Image markImage = mark.gameObject.AddComponent<Image>();
                markImage.color = Theme.ScaleMark;
                markImage.raycastTarget = false;
            }

            RectTransform cuts = UiFactory.Child(column, "Cortes");
            cuts.gameObject.AddComponent<LayoutElement>().preferredHeight = TextSize.Note + 12;
            Cut(cuts, partialFrom, partialCut);
            Cut(cuts, totalFrom, totalCut);

            UiFactory.Label(column, label, TextSize.Emphasis, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(column, note, TextSize.Note, Theme.MutedInk);
            return column;
        }

        private const int ScaleHeight = 40;

        private const int ScaleMarkWidth = 10;

        private static void Zone(RectTransform bar, float from, float to, Color color)
        {
            RectTransform zone = UiFactory.Child(bar, "Tramo");
            zone.anchorMin = new Vector2(from, 0f);
            zone.anchorMax = new Vector2(to, 1f);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
            Image image = zone.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Cut(RectTransform cuts, int percent, string written)
        {
            TextMeshProUGUI text = UiFactory.Label(cuts, written, TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(percent / 100f, 0.5f);
            rect.sizeDelta = new Vector2(200f, TextSize.Note + 12);
            text.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>
        /// Antes y ahora (D8-3b, idea 6): dos cajas lado a lado con un nombre chico y un monto en letra
        /// de máquina (el segundo en amarillo, porque es lo tuyo de ahora), y abajo la diferencia al mes
        /// y al año en palabras, en rojo si es menos plata.
        /// </summary>
        public static RectTransform Compare(Transform parent, IReadOnlyList<(string Label, string Amount)> boxes, string note, bool bad)
        {
            RectTransform column = Stack(parent, "Antes y ahora", 12);
            RectTransform line = UiFactory.Child(column, "Cajas");
            HorizontalLayoutGroup row = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 20;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            for (int i = 0; i < boxes.Count; i++)
            {
                RectTransform box = UiFactory.Child(line, "Caja");
                Image frame = box.gameObject.AddComponent<Image>();
                frame.sprite = Frame;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.color = Theme.StrongRule;
                frame.raycastTarget = false;
                VerticalLayoutGroup layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(24, 24, 18, 20);
                layout.spacing = 6;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                UiFactory.Label(box, boxes[i].Label, TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
                TextMeshProUGUI amount = UiFactory.Label(box, boxes[i].Amount, TextSize.Title, i == boxes.Count - 1 ? Theme.YoursInk : Theme.Ink, FontStyles.Bold, Face.Mono);
                amount.textWrappingMode = TextWrappingModes.NoWrap;
                amount.enableAutoSizing = true;
                amount.fontSizeMin = TextSize.Body;
                amount.fontSizeMax = TextSize.Title;
            }

            if (note.Length > 0)
            {
                UiFactory.Label(column, note, TextSize.Body, bad ? Theme.Bad : Theme.Good, FontStyles.Normal, Face.Mono);
            }

            return column;
        }

        // ─── Tu sueldo frente al país (D15-3h4) ───

        /// <summary>
        /// Dónde queda tu sueldo frente al país (D15-3h4, idea 10): el título ("Tu sueldo en Chile"),
        /// una barra de lado a lado con 10 marcas (cada una es 1 de cada 10 que trabajan) llena en
        /// amarillo (lo tuyo) hasta donde llegas, la frase que lo dice con números y la fuente
        /// oficial. Devuelve el relleno, para que crezca al entrar.
        /// </summary>
        public static RectTransform CountryStanding(Transform parent, string title, float share, string sentence, string source)
        {
            RectTransform block = Stack(parent, "Frente al país", 12);
            UiFactory.Label(block, title.ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);

            RectTransform bar = UiFactory.Child(block, "Barra del país");
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = Theme.Rule;
            back.raycastTarget = false;
            LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = CountryBarHeight;

            RectTransform fill = UiFactory.Child(bar, "Hasta donde llegas");
            UiFactory.Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
            Image yours = fill.gameObject.AddComponent<Image>();
            yours.color = Theme.Accent;
            yours.raycastTarget = false;

            // Las marcas de cada décimo, encima del relleno, para contar "de cada 10" con la vista.
            for (int i = 1; i < 10; i++)
            {
                RectTransform tick = UiFactory.Child(bar, "Marca");
                tick.anchorMin = new Vector2(i / 10f, 0f);
                tick.anchorMax = new Vector2(i / 10f, 1f);
                tick.sizeDelta = new Vector2(CountryTickWidth, 0f);
                Image line = tick.gameObject.AddComponent<Image>();
                line.color = Theme.Background;
                line.raycastTarget = false;
            }

            UiFactory.Label(block, sentence, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(block, source, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            return fill;
        }

        /// <summary>Alto de la barra de tu sueldo frente al país.</summary>
        private const int CountryBarHeight = 28;

        /// <summary>Ancho de cada marca de la barra del país.</summary>
        private const int CountryTickWidth = 4;

        // ─── Tu banco (D15-3h3) ───

        /// <summary>
        /// La tarjeta de tu banco, arriba de todo (D15-3h3, aprobada por Isaias el 03-12-2026): el
        /// banco y tu cuenta, el nivel de tu tarjeta de crédito escrito en la esquina, el chip, el
        /// saldo grande y tu nombre como titular. Su color sale del nivel (ver
        /// <see cref="Theme.BankCardFill"/>), pero el nivel siempre va escrito. Si el banco te la
        /// bloqueó, una franja roja de lado a lado dice por qué.
        /// </summary>
        public static RectTransform BankCard(Transform parent, int tier, string bankId, string bank, string account, string level,
            string balanceCaption, string balance, string holderCaption, string holder, string? blocked)
        {
            Color ink = Theme.BankCardInk(tier);
            Color muted = Theme.BankCardMutedInk(tier);
            RectTransform edge = UiFactory.Column(parent, "Tarjeta del banco", 3, 0, Theme.BankCardEdge);
            RectTransform card = UiFactory.Column(edge, "Frente", 44, 14, Theme.BankCardFill(tier, bankId));
            card.gameObject.AddComponent<LayoutElement>().minHeight = BankCardHeight;

            RectTransform top = Line(card, "Banco");
            TextMeshProUGUI name = UiFactory.Label(top, bank, TextSize.Subtitle, ink, FontStyles.Normal, Face.Title);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (level.Length > 0)
            {
                TextMeshProUGUI kind = UiFactory.Label(top, level.ToUpperInvariant(), TextSize.Body, ink, FontStyles.Bold, Face.Mono);
                kind.alignment = TextAlignmentOptions.Right;
                KeepWhole(kind);
            }

            RectTransform middle = Line(card, "Chip");
            RectTransform chip = UiFactory.Child(middle, "Chip");
            UiFactory.RoundedImage(chip.gameObject, Theme.BankCardChip).raycastTarget = false;
            LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
            chipSize.minWidth = chipSize.preferredWidth = 92;
            chipSize.minHeight = chipSize.preferredHeight = 68;
            UiFactory.Label(middle, account, TextSize.Note, muted).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            UiFactory.Label(card, balanceCaption.ToUpperInvariant(), TextSize.Note, muted, FontStyles.Bold, Face.Mono);
            TextMeshProUGUI amount = UiFactory.Label(card, balance, TextSize.Amount, ink, FontStyles.Bold, Face.Mono);
            amount.textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform bottom = Stack(card, "Titular", 2);
            UiFactory.Label(bottom, holderCaption.ToUpperInvariant(), TextSize.Note, muted, FontStyles.Bold, Face.Mono);
            UiFactory.Label(bottom, holder.ToUpperInvariant(), TextSize.Body, ink, FontStyles.Bold, Face.Mono);

            if (!string.IsNullOrEmpty(blocked))
            {
                RectTransform band = UiFactory.Column(edge, "Bloqueada", 24, 0, Theme.Bad);
                UiFactory.Label(band, blocked!, TextSize.Note, Theme.BreakingInk, FontStyles.Bold, Face.Mono);
            }

            return edge;
        }

        /// <summary>Alto mínimo de la tarjeta del banco (casi la forma de una tarjeta de verdad).</summary>
        private const int BankCardHeight = 470;

        /// <summary>
        /// Una puerta de tu banco (D15-3h3, idea 3A): su nombre grande, un solo dato de hoy debajo
        /// y una flecha. Toda la fila se toca. Si el dato es malo, va en rojo y con la palabra
        /// que lo dice (el color nunca va solo: el dato ya dice "atrasadas" o "DICOM").
        /// </summary>
        public static RectTransform Door(Transform parent, string title, string fact, bool bad, UnityAction onClick)
        {
            RectTransform row = Stack(parent, "Puerta", 0);
            Rule(row);
            RectTransform line = Line(row, "Contenido");
            line.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 26, 26);
            RectTransform words = Stack(line, "Qué es", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(words, fact, TextSize.Note, bad ? Theme.Bad : Theme.MutedInk, bad ? FontStyles.Bold : FontStyles.Normal, Face.Mono);
            TextMeshProUGUI arrow = UiFactory.Label(line, "›", TextSize.BigTitle, Theme.MutedInk, FontStyles.Bold);
            KeepWhole(arrow);

            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            row.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
            return row;
        }

        /// <summary>Ancho que deja libre la línea de arriba del expediente cerrado, para el timbre.</summary>
        private const float ClosedFileStampRoom = 270f;

        /// <summary>Cuánto se entra la línea de "cuántas vidas lo logran", para que quede bajo el nombre del sello y no bajo su marca.</summary>
        private const float ClosedFileOddsIndent = 34f;

        /// <summary>
        /// El expediente cerrado de una vida (D15-5f, idea 16): papel beige con "Expediente
        /// cerrado" y los años, el nombre grande, cuánto vivió y un sello por línea. Lo logrado va
        /// en verde oscuro, en negrita y con su marca (■); lo que faltó va con su marca vacía (□) y
        /// la palabra "no logrado" escrita: el color nunca va solo. Devuelve los sellos logrados,
        /// para que caigan uno tras otro. Bajo cada sello, en letra chica, cuántas vidas lo logran
        /// (D15-6f, idea 30: "Lo logra 1 de cada 12 vidas"), y al pie de dónde sale esa cuenta.
        /// </summary>
        public static List<RectTransform> ClosedFile(Transform parent, string kicker, string name, string lived,
            IEnumerable<(string Label, bool Done, string Odds)> seals, string count, string notDone, string oddsSource, out RectTransform file)
        {
            file = Stack(parent, "Expediente cerrado", 10);
            Image paper = file.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            file.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 32, 26, 30);

            // La línea de arriba deja libre la esquina donde cae el timbre "Cerrado", para que no tape los años.
            TextMeshProUGUI head = UiFactory.Label(file, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            head.textWrappingMode = TextWrappingModes.Normal;
            head.margin = new Vector4(0f, 0f, ClosedFileStampRoom, 0f);
            UiFactory.Label(file, name, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(file, lived, TextSize.Body, Theme.PaperInk);
            RuleOf(file, Theme.PaperRule, 2);

            var stamped = new List<RectTransform>();
            foreach ((string label, bool done, string odds) in seals)
            {
                TextMeshProUGUI line = done
                    ? UiFactory.Label(file, "■ " + label, TextSize.Emphasis, Theme.GoodPaperInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono)
                    : UiFactory.Label(file, "□ " + label + " · " + notDone, TextSize.Body, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                if (done)
                {
                    stamped.Add(line.rectTransform);
                }

                if (odds.Length > 0)
                {
                    TextMeshProUGUI share = UiFactory.Label(file, odds, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
                    share.margin = new Vector4(ClosedFileOddsIndent, -6f, 0f, 4f);
                }
            }

            RuleOf(file, Theme.PaperRule, 2);
            UiFactory.Label(file, count, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            if (oddsSource.Length > 0)
            {
                UiFactory.Label(file, oddsSource, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }
            return stamped;
        }

        /// <summary>
        /// La hoja del calendario del mes (D15-5e, idea 12): papel beige con los agujeros del
        /// anillado arriba, el mes grande, el año y tu edad, y lo que trae el mes con un punto por
        /// línea (lo atrasado en rojo y con su palabra: el color nunca va solo). Sin días.
        /// </summary>
        public static RectTransform CalendarSheet(Transform parent, string month, string yearLine, string heading,
            IEnumerable<(string Text, bool Bad)> items, string empty)
        {
            RectTransform sheet = Stack(parent, "Hoja del calendario", 6);
            Image paper = sheet.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(32, 32, 12, 20);

            // Los agujeros del anillado: la hoja es de un calendario de pared.
            RectTransform rings = Line(sheet, "Anillado");
            HorizontalLayoutGroup ringLayout = rings.GetComponent<HorizontalLayoutGroup>();
            ringLayout.childAlignment = TextAnchor.MiddleCenter;
            ringLayout.spacing = CalendarRingGap;
            for (int i = 0; i < CalendarRings; i++)
            {
                Icons.Place(rings, Icons.Disc, CalendarRingSize, Theme.Background);
            }

            // El mes grande y, a su lado, el año y tu edad: en una sola línea, para que la hoja
            // sea baja y deje ver lo que pasó debajo.
            RectTransform top = Line(sheet, "Mes");
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childAlignment = TextAnchor.LowerLeft;
            topLayout.spacing = 20;
            TextMeshProUGUI monthLabel = UiFactory.Label(top, month, TextSize.BigTitle, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            KeepWhole(monthLabel);
            TextMeshProUGUI year = UiFactory.Label(top, yearLine, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            year.textWrappingMode = TextWrappingModes.Normal;
            year.alignment = TextAlignmentOptions.BottomRight;
            year.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            bool any = false;
            foreach ((string text, bool bad) in items)
            {
                if (!any)
                {
                    RuleOf(sheet, Theme.PaperRule, 2);
                    if (heading.Length > 0)
                    {
                        UiFactory.Label(sheet, heading, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
                    }
                }

                any = true;
                UiFactory.Label(sheet, (bad ? "▼ " : "· ") + text, TextSize.Body, bad ? Theme.BadPaperInk : Theme.PaperInk, bad ? FontStyles.Bold : FontStyles.Normal);
            }

            if (!any && empty.Length > 0)
            {
                RuleOf(sheet, Theme.PaperRule, 2);
                UiFactory.Label(sheet, empty, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            return sheet;
        }

        /// <summary>
        /// Una decisión chica en carta (D15-7, ideas 17 y 32, de Reigns): un papel con cuándo llegó,
        /// "Decisión pequeña · no detiene el tiempo", quién te pregunta en grande, lo que pasa y, al pie,
        /// las dos opciones (la primera con su flecha a la izquierda, la segunda a la derecha) y los
        /// puntos de lo que mueve, cada uno con su ícono y su palabra (nunca solo un color), sin decir
        /// si sube o baja. La carta se puede deslizar: devuelve su <see cref="CardSwipe"/>.
        /// </summary>
        public static CardSwipe DecisionCard(Transform parent, string when, string kicker, string? who, string text, string? remembered,
            string left, string right, string touchTitle, IEnumerable<(string Id, string Label)> touches,
            out TextMeshProUGUI leftLabel, out TextMeshProUGUI rightLabel)
        {
            RectTransform card = Stack(parent, "Carta", 14);
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 28);

            card.GetComponent<VerticalLayoutGroup>().spacing = 18;
            // Arriba, en chico y apagado, cuándo y qué es; después, grande, con quién y qué pasa.
            UiFactory.Label(card, when + "  ·  " + kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            RuleOf(card, Theme.PaperRule, 2);
            if (!string.IsNullOrEmpty(who))
            {
                UiFactory.Label(card, who!, TextSize.Title, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            }

            UiFactory.Label(card, text, TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal);
            if (!string.IsNullOrEmpty(remembered))
            {
                // "Esto se recuerda": aunque sea chica, lo que elijas puede volver años después.
                UiFactory.Label(card, remembered!, TextSize.Note, Theme.Brand, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            }

            // Las dos opciones, cada una en su propia caja con la flecha grande del lado al que va,
            // separadas para que se lean como dos caminos distintos.
            RectTransform sides = Line(card, "Lados");
            HorizontalLayoutGroup sidesLayout = sides.GetComponent<HorizontalLayoutGroup>();
            sidesLayout.spacing = 20;
            sidesLayout.childForceExpandHeight = true;
            sidesLayout.childAlignment = TextAnchor.UpperLeft;
            // Las dos cajas del mismo alto, el de la opción más larga; nunca más.
            sides.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0;
            leftLabel = CardSide(sides, "Izquierda", "←", left, TextAlignmentOptions.TopLeft);
            rightLabel = CardSide(sides, "Derecha", "→", right, TextAlignmentOptions.TopRight);

            // Idea 32: lo que mueve, en fichas amarillas (lo tuyo) con ícono y palabra; no dice si sube o baja.
            UiFactory.Label(card, touchTitle, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
            RectTransform? chipsRow = null;
            int inRow = 0;
            foreach ((string id, string label) in touches)
            {
                if (chipsRow == null || inRow == CardChipsPerRow)
                {
                    chipsRow = Line(card, "Lo que mueve");
                    chipsRow.GetComponent<HorizontalLayoutGroup>().spacing = 14;
                    inRow = 0;
                }

                RectTransform chip = Line(chipsRow, "Ficha " + id);
                HorizontalLayoutGroup chipLayout = chip.GetComponent<HorizontalLayoutGroup>();
                chipLayout.spacing = 8;
                chipLayout.padding = new RectOffset(16, 20, 8, 8);
                UiFactory.RoundedImage(chip.gameObject, Theme.Accent).raycastTarget = false;
                Icons.Place(chip, TouchIcon(id), CardTouchIcon, Theme.AccentText);
                UiFactory.Label(chip, label, TextSize.Note, Theme.AccentText, FontStyles.Bold, Face.Body);
                inRow++;
            }

            return card.gameObject.AddComponent<CardSwipe>();
        }

        /// <summary>
        /// El dado (de BitLife, regla de Isaias del 12-12-2026): un botón con el dado dibujado y su palabra ("Al azar"),
        /// para que el juego elija una opción al azar cuando no sabes cuál. Nunca decide solo: muestra la opción y eliges tú.
        /// </summary>
        public static RectTransform DiceButton(Transform parent, string label, UnityAction onClick, Color? ink = null)
        {
            RectTransform row = Line(parent, "Dado");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleCenter;
            RectTransform dice = UiFactory.Child(row, "Al azar");
            Image frame = dice.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = ink ?? Theme.Accent;
            UnityEngine.UI.Button button = dice.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(onClick);
            LayoutElement size = dice.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ButtonHeight;
            size.minHeight = size.preferredHeight = ButtonHeight;
            Image icon = Icons.Place(dice, Icons.Dice, 64, ink ?? Theme.Accent);
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            UiFactory.Label(row, label, TextSize.Body, ink ?? Theme.BrandInk, FontStyles.Bold, Face.Mono);
            return row;
        }

        /// <summary>El dado solo, cuadrado y del tamaño de un botón, para ir al lado del botón que confirma una carta.</summary>
        public static UnityEngine.UI.Button DiceSquare(Transform parent, Color ink, Color back, UnityAction onClick)
        {
            RectTransform dice = UiFactory.Child(parent, "Al azar");
            Image fill = UiFactory.RoundedImage(dice.gameObject, back);
            UnityEngine.UI.Button button = dice.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = fill;
            button.onClick.AddListener(onClick);
            LayoutElement size = dice.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ButtonHeight;
            size.minHeight = size.preferredHeight = ButtonHeight;
            RectTransform icon = Icons.Place(dice, Icons.Dice, 72, ink).rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = Vector2.zero;
            return button;
        }

        /// <summary>Lado del ícono de cada punto de lo que mueve una carta.</summary>
        private const float CardTouchIcon = 30f;

        /// <summary>Cuántas fichas de lo que mueve caben en una fila de la carta.</summary>
        private const int CardChipsPerRow = 3;

        /// <summary>Una opción de la carta: su caja, la flecha grande del lado al que va y el texto.</summary>
        private static TextMeshProUGUI CardSide(Transform parent, string name, string arrow, string text, TextAlignmentOptions alignment)
        {
            RectTransform box = Stack(parent, name, 6);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(20, 20, 14, 18);
            UiFactory.RoundedImage(box.gameObject, Theme.PaperOption).raycastTarget = false;
            LayoutElement boxSize = box.gameObject.AddComponent<LayoutElement>();
            boxSize.flexibleWidth = 1;
            boxSize.flexibleHeight = 0;
            TextMeshProUGUI arrowLabel = UiFactory.Label(box, arrow, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);
            arrowLabel.alignment = alignment;
            TextMeshProUGUI label = UiFactory.Label(box, text, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Body);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = alignment;
            return label;
        }

        /// <summary>El ícono de lo que mueve una carta: el de su sección o su barra cuando la hay; si no, un punto.</summary>
        private static string TouchIcon(string id)
        {
            switch (id)
            {
                case "dinero":
                    return Icons.Money;
                case "energia":
                    return "barra.energia";
                case "animo":
                    return "barra.felicidad";
                case "salud":
                    return Icons.Health;
                case "gente":
                    return Icons.People;
                case "pega":
                    return Icons.Work;
                case "estudio":
                    return Icons.Studies;
                default:
                    return Icons.Disc;
            }
        }

        /// <summary>
        /// Tu año en cifras (idea 25): un papel que llega después de la hoja de enero. Arriba el año y
        /// tu edad, el título grande y, en letra de máquina, lo que ganaste, gastaste y te quedó; abajo,
        /// con quién más viviste, el título de tu año y lo que volvió de tu pasado. Lo bueno lleva ▲ y
        /// lo malo ▼ además de su color, y cada línea dice con palabras qué es.
        /// </summary>
        /// <param name="money">Qué es, el monto y su tono (1 bueno, -1 malo, 0 ninguno).</param>
        /// <param name="life">Lo mismo, para lo que viviste.</param>
        public static RectTransform YearSheet(Transform parent, string kicker, string title,
            IEnumerable<(string Label, string Value, int Tone)> money, IEnumerable<(string Label, string Value, int Tone)> life)
        {
            RectTransform sheet = Stack(parent, "Tu año en cifras", 10);
            Image paper = sheet.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 32);

            UiFactory.Label(sheet, kicker, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            TextMeshProUGUI head = UiFactory.Label(sheet, title, TextSize.BigTitle, Theme.PaperInk, FontStyles.UpperCase, Face.Title);
            head.textWrappingMode = TextWrappingModes.Normal;

            bool first = true;
            foreach ((string label, string value, int tone) in money)
            {
                if (first)
                {
                    RuleOf(sheet, Theme.PaperRule, 2);
                    first = false;
                }

                RectTransform line = Line(sheet, "Cifra");
                Color ink = tone > 0 ? Theme.GoodPaperInk : tone < 0 ? Theme.BadPaperInk : Theme.PaperInk;
                TextMeshProUGUI name = UiFactory.Label(line, Marked(label, tone), TextSize.Body, ink, tone != 0 ? FontStyles.Bold : FontStyles.Normal);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI amount = UiFactory.Label(line, value, TextSize.Emphasis, ink, FontStyles.Bold, Face.Mono);
                amount.alignment = TextAlignmentOptions.Right;
                KeepWhole(amount);
            }

            first = true;
            foreach ((string label, string value, int tone) in life)
            {
                if (first)
                {
                    RuleOf(sheet, Theme.PaperRule, 2);
                    first = false;
                }

                Color ink = tone > 0 ? Theme.GoodPaperInk : tone < 0 ? Theme.BadPaperInk : Theme.PaperMutedInk;
                UiFactory.Label(sheet, Marked(label, tone).ToUpperInvariant(), TextSize.Note, ink, FontStyles.Bold, Face.Mono);
                UiFactory.Label(sheet, value, TextSize.Body, Theme.PaperInk);
            }

            return sheet;
        }

        /// <summary>"▲ Te quedó", "▼ Volvió un error": la forma dice si es bueno o malo, no solo el color.</summary>
        private static string Marked(string label, int tone) => tone > 0 ? "▲ " + label : tone < 0 ? "▼ " + label : label;

        private const int CalendarRings = 6;
        private const int CalendarRingSize = 14;
        private const int CalendarRingGap = 96;

        /// <summary>
        /// Una parada de la línea de tu vida (D15-5d): la edad grande a la izquierda, un punto sobre
        /// la línea que baja (amarillo un hito tuyo, rojo un error que vuelve, verde algo bueno que
        /// vuelve) y a la derecha lo que pasó. Lo que vuelve lleva su palabra arriba con su flecha
        /// ("▼ Vuelve un error"): el color nunca va solo. Se toca para abrir el capítulo de ese año.
        /// </summary>
        public static RectTransform LifeStop(Transform parent, string age, string text, string tag, string detail, RowTone tone, bool milestone, UnityAction onClick) =>
            LifeStop(parent, age, text, tag, detail, tone, milestone, onClick, out _);

        /// <summary>Una parada de la línea de tu vida; <paramref name="words"/> es la columna de lo que pasó (para ponerle la foto del año).</summary>
        public static RectTransform LifeStop(Transform parent, string age, string text, string tag, string detail, RowTone tone, bool milestone, UnityAction onClick,
            out RectTransform words)
        {
            RectTransform row = Line(parent, "Parada");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.padding = new RectOffset(0, 0, 0, 0);

            TextMeshProUGUI ageLabel = UiFactory.Label(row, age, TextSize.Emphasis, milestone ? Theme.Ink : Theme.MutedInk, FontStyles.Bold, Face.Mono);
            ageLabel.alignment = TextAlignmentOptions.TopRight;
            LayoutElement ageSize = ageLabel.gameObject.AddComponent<LayoutElement>();
            ageSize.minWidth = ageSize.preferredWidth = LifeStopAgeWidth;

            // La línea que baja por toda la parada, con el punto arriba.
            RectTransform spine = UiFactory.Child(row, "Linea de la vida");
            LayoutElement spineSize = spine.gameObject.AddComponent<LayoutElement>();
            spineSize.minWidth = spineSize.preferredWidth = LifeStopSpineWidth;
            spineSize.flexibleHeight = 1;
            RectTransform rail = UiFactory.Child(spine, "Riel");
            Image railImage = rail.gameObject.AddComponent<Image>();
            railImage.color = Theme.FadedInk;
            railImage.raycastTarget = false;
            rail.anchorMin = new Vector2(0.5f, 0f);
            rail.anchorMax = new Vector2(0.5f, 1f);
            rail.sizeDelta = new Vector2(LifeStopRail, 0f);
            rail.anchoredPosition = Vector2.zero;
            Color dot = tone == RowTone.Bad ? Theme.Bad : tone == RowTone.Good ? Theme.Good : milestone ? Theme.YoursInk : Theme.MutedInk;
            Image point = Icons.Place(spine, Icons.Disc, LifeStopDot, dot);
            RectTransform pointRect = point.rectTransform;
            pointRect.anchorMin = pointRect.anchorMax = new Vector2(0.5f, 1f);
            pointRect.pivot = new Vector2(0.5f, 1f);
            pointRect.anchoredPosition = new Vector2(0f, -10f);

            words = Stack(row, "Qué pasó", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            words.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 34);
            if (tag.Length > 0)
            {
                string arrow = tone == RowTone.Bad ? "▼ " : tone == RowTone.Good ? "▲ " : "↺ ";
                UiFactory.Label(words, arrow + tag, TextSize.Note, tone == RowTone.Bad ? Theme.Bad : tone == RowTone.Good ? Theme.Good : Theme.MutedInk,
                    FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            }

            UiFactory.Label(words, text, milestone ? TextSize.Emphasis : TextSize.Body, Theme.Ink, FontStyles.Normal, milestone ? Face.Title : Face.Body);
            if (detail.Length > 0)
            {
                UiFactory.Label(words, detail, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            }

            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            row.gameObject.AddComponent<LayoutElement>().minHeight = TouchHeight;
            return row;
        }

        /// <summary>
        /// La foto del año (D15-6g, idea 26): como una foto impresa, con borde de papel, el momento en
        /// 3D y abajo dónde y con quién, a mano (es una frase corta). Va dentro de una parada de la
        /// línea de tu vida.
        /// </summary>
        public static RectTransform YearPhoto(Transform parent, Texture picture, string caption)
        {
            RectTransform print = Stack(parent, "Foto del año", 6);
            Image paper = print.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            print.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(YearPhotoBorder, YearPhotoBorder, YearPhotoBorder, YearPhotoBorder);
            Photo(print, picture, false, YearPhotoHeight);
            TextMeshProUGUI words = UiFactory.Label(print, caption, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Hand);
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.overflowMode = TextOverflowModes.Ellipsis;
            return print;
        }

        /// <summary>Alto de la foto del año dentro de su papel.</summary>
        private const int YearPhotoHeight = 300;

        /// <summary>El borde de papel de la foto del año.</summary>
        private const int YearPhotoBorder = 14;

        private const int LifeStopAgeWidth = 96;
        private const int LifeStopSpineWidth = 36;
        private const int LifeStopRail = 3;
        private const int LifeStopDot = 26;

        /// <summary>
        /// La tapa de tu carpeta (D15-5c): una carpeta de cartón con su pestaña arriba a la
        /// izquierda, de quién es (en letra de máquina), su nombre grande y cuántos papeles tiene.
        /// </summary>
        public static RectTransform FolderCover(Transform parent, string owner, string title, string count)
        {
            RectTransform folder = Stack(parent, "Tapa de la carpeta", 0);

            // La pestaña de la carpeta, del mismo cartón.
            RectTransform tabLine = Line(folder, "Pestaña");
            RectTransform tab = UiFactory.Child(tabLine, "Lengüeta");
            Image tabImage = tab.gameObject.AddComponent<Image>();
            tabImage.sprite = Straight;
            tabImage.type = Image.Type.Sliced;
            tabImage.color = Theme.Folder;
            tabImage.raycastTarget = false;
            LayoutElement tabSize = tab.gameObject.AddComponent<LayoutElement>();
            tabSize.minWidth = tabSize.preferredWidth = FolderTabWidth;
            tabSize.minHeight = tabSize.preferredHeight = FolderTabHeight;

            RectTransform cover = Stack(folder, "Cartón", 8);
            Image coverImage = cover.gameObject.AddComponent<Image>();
            coverImage.sprite = Straight;
            coverImage.type = Image.Type.Sliced;
            coverImage.color = Theme.Folder;
            coverImage.raycastTarget = false;
            cover.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 28, 32);
            UiFactory.Label(cover, owner, TextSize.Note, Theme.FolderInk, FontStyles.UpperCase, Face.Mono);
            UiFactory.Label(cover, title, TextSize.BigTitle, Theme.FolderInk, FontStyles.Normal, Face.Title);
            UiFactory.Label(cover, count, TextSize.Body, Theme.FolderInk, FontStyles.Bold, Face.Mono);
            return folder;
        }

        /// <summary>
        /// Un papel de la carpeta, cerrado (D15-5c): una hoja beige con el ícono de su pestaña, su
        /// nombre, quién lo dio y cuándo; a la derecha su pestaña y su timbre con la palabra escrita
        /// (en rojo si es malo: el color nunca va solo). Se toca para abrirlo.
        /// </summary>
        public static RectTransform PaperSlip(Transform parent, string icon, string title, string line, string tag, string stamp, bool bad, UnityAction onClick)
        {
            RectTransform slip = Line(parent, "Papel");
            Image paper = slip.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            HorizontalLayoutGroup layout = slip.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 24);
            layout.spacing = 24;

            Icons.Place(slip, icon, PaperIconSize, Theme.PaperMutedInk);
            RectTransform words = Stack(slip, "Qué papel es", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            if (line.Length > 0)
            {
                UiFactory.Label(words, line, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            RectTransform side = Stack(slip, "Pestaña y timbre", 6);
            TextMeshProUGUI tagLabel = UiFactory.Label(side, tag, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            tagLabel.alignment = TextAlignmentOptions.Right;
            KeepWhole(tagLabel);
            TextMeshProUGUI stampLabel = UiFactory.Label(side, stamp, TextSize.Note, bad ? Theme.BadPaperInk : Theme.GoodPaperInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            stampLabel.alignment = TextAlignmentOptions.Right;
            KeepWhole(stampLabel);

            UnityEngine.UI.Button button = slip.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = paper;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            slip.gameObject.AddComponent<LayoutElement>().minHeight = ButtonHeight;
            return slip;
        }

        private const int FolderTabWidth = 240;
        private const int FolderTabHeight = 36;
        private const int PaperIconSize = 52;

        /// <summary>
        /// El dial de tu puntaje (D15-3h3): medio aro con los tramos del país y la aguja en tu
        /// puntaje, el número grande debajo y la frase de tu tramo. Abajo la leyenda: cada tramo
        /// con su color, su frase y desde dónde parte; el tuyo en negrita y con
        /// <paramref name="here"/> escrito. Devuelve el dial, para que la aguja suba al entrar.
        /// </summary>
        public static DialGraph Dial(Transform parent, int score, int max, IReadOnlyList<int> starts, IReadOnlyList<string> phrases, int band, string here)
        {
            RectTransform block = Stack(parent, "Dial del puntaje", 18);

            RectTransform area = UiFactory.Child(block, "Dial");
            LayoutElement size = area.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = DialHeight;
            area.gameObject.AddComponent<CanvasRenderer>();
            DialGraph dial = area.gameObject.AddComponent<DialGraph>();
            dial.raycastTarget = false;
            var bands = new List<(float, Color)>();
            for (int i = 0; i < starts.Count; i++)
            {
                bands.Add((i == 0 ? 0f : starts[i] / (float)max, Theme.ScoreBand(i)));
            }

            dial.Set(bands, score / (float)max, Theme.Ink);

            TextMeshProUGUI number = UiFactory.Label(block, score.ToString(), TextSize.Score, Theme.Ink, FontStyles.Bold, Face.Mono);
            number.alignment = TextAlignmentOptions.Center;
            if (band >= 0 && band < phrases.Count)
            {
                TextMeshProUGUI phrase = UiFactory.Label(block, phrases[band], TextSize.Subtitle, Theme.ScoreBand(band), FontStyles.Bold);
                phrase.alignment = TextAlignmentOptions.Center;
            }

            RectTransform legend = Stack(block, "Tramos", 10);
            for (int i = starts.Count - 1; i >= 0; i--)
            {
                bool yours = i == band;
                int to = i + 1 < starts.Count ? starts[i + 1] - 1 : max;
                RectTransform entry = Line(legend, "Tramo");
                entry.GetComponent<HorizontalLayoutGroup>().spacing = 16;
                RectTransform square = UiFactory.Child(entry, "Color");
                LayoutElement side = square.gameObject.AddComponent<LayoutElement>();
                side.minWidth = side.preferredWidth = side.minHeight = side.preferredHeight = LegendSquare;
                Image fill = square.gameObject.AddComponent<Image>();
                fill.color = Theme.ScoreBand(i);
                fill.raycastTarget = false;
                string text = phrases[i] + " · " + starts[i] + "-" + to + (yours ? " · " + here : string.Empty);
                UiFactory.Label(entry, text, TextSize.Note, yours ? Theme.Ink : Theme.MutedInk, yours ? FontStyles.Bold : FontStyles.Normal)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return dial;
        }

        /// <summary>Alto del medio aro del puntaje.</summary>
        private const int DialHeight = 330;

        // ─── Ayudas de este archivo ───

        /// <summary>Una columna sin fondo ni margen, que ocupa todo el ancho.</summary>
        // ─── Avisos que bajan (D15-5b, idea 13) ───

        /// <summary>
        /// Un aviso del celular que baja arriba de la pantalla: a la izquierda la franja con el
        /// color de su app; el nombre de la app escrito (el color nunca va solo), de quién viene y
        /// qué dice; a la derecha la cruz para cerrarlo, del tamaño de un botón. Tocar el aviso
        /// lo abre. <paramref name="onClose"/> recibe el aviso, para quitarlo.
        /// </summary>
        /// <param name="logoId">El logo de la app (idea 13 de los logos, 07-12-2026): si lo tiene, el aviso
        /// se reconoce por su logo y no lleva ni la franja ni el nombre de la app; null si no tiene.</param>
        public static RectTransform Notice(Transform parent, Color app, string appName, string from, string text, string closeLabel,
            UnityAction onTap, UnityAction<RectTransform> onClose, string? logoId = null)
        {
            bool logo = logoId != null && AppLogos.Has(logoId);
            string head = logo ? from : from.Length > 0 ? appName + " · " + from : appName;
            RectTransform? card = null;
            card = NoticeCard(parent, app, head, words => UiFactory.Label(words, text, TextSize.Body, Theme.Ink),
                closeLabel, onTap, () => onClose(card!), logo ? logoId : null);
            return card;
        }

        /// <summary>
        /// Avisos agrupados (D15-6e, idea 31 aprobada por Isaias el 06-12-2026, de las notificaciones
        /// agrupadas de iOS): varias cosas de la misma app bajan juntas en un solo aviso, con cuántas
        /// son junto al nombre ("Mensajito · 3 mensajes"), una línea por persona o movimiento y
        /// "y N más" si quedan fuera. Debajo asoman dos hojas, como un mazo de avisos: el número
        /// siempre va escrito, las hojas solo acompañan. Devuelve el grupo entero (para cerrarlo).
        /// </summary>
        /// <param name="faces">La foto carnet de cada línea (el resumen de tu costumbre, idea 44); null si no van caras.</param>
        public static RectTransform NoticeGroup(Transform parent, Color app, string appName, string countLabel,
            IReadOnlyList<string> froms, IReadOnlyList<string> texts, string more, string closeLabel,
            UnityAction onTap, UnityAction<RectTransform> onClose, IReadOnlyList<Texture?>? faces = null, string? logoId = null)
        {
            RectTransform group = Stack(parent, "Avisos agrupados", 0);
            VerticalLayoutGroup layout = group.GetComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            // Con logo (idea 13 de los logos), el mazo va bajo su sello: el logo y cuántos son ("3 mensajes").
            bool logo = logoId != null && AppLogos.Has(logoId);
            string head = logo ? countLabel : countLabel.Length > 0 ? appName + " · " + countLabel : appName;
            NoticeCard(group, app, head, words =>
            {
                for (int i = 0; i < froms.Count && i < texts.Count; i++)
                {
                    Transform holder = words;
                    if (faces != null && i < faces.Count && faces[i] != null)
                    {
                        RectTransform row = Line(words, "Línea con cara");
                        row.GetComponent<HorizontalLayoutGroup>().spacing = 14;
                        Carnet(row, faces[i], NoticeFaceWidth);
                        holder = row;
                    }

                    TextMeshProUGUI line = UiFactory.Label(holder, "<b>" + froms[i] + "</b>   " + texts[i], TextSize.Body, Theme.Ink);
                    if (holder != words)
                    {
                        line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    }

                    line.richText = true;
                    line.textWrappingMode = TextWrappingModes.NoWrap;
                    line.overflowMode = TextOverflowModes.Ellipsis;
                }

                if (more.Length > 0)
                {
                    UiFactory.Label(words, more, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
                }
            }, closeLabel, onTap, () => onClose(group), logo ? logoId : null);

            NoticeSheet(group, NoticeSheetInset, Theme.NoticeSheet);
            NoticeSheet(group, NoticeSheetInset * 2, Theme.NoticeSheetBack);
            return group;
        }

        /// <summary>Ancho de la foto carnet chica de una línea de aviso agrupado.</summary>
        private const int NoticeFaceWidth = 48;

        /// <summary>Cuánto se entra cada hoja que asoma bajo un aviso agrupado, de cada lado.</summary>
        private const int NoticeSheetInset = 22;

        /// <summary>Alto de cada hoja que asoma bajo un aviso agrupado.</summary>
        private const float NoticeSheetHeight = 9f;

        private static void NoticeSheet(Transform group, int inset, Color color)
        {
            RectTransform row = UiFactory.Child(group, "Hoja debajo");
            HorizontalLayoutGroup rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(inset, inset, 0, 0);
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;
            LayoutElement rowSize = row.gameObject.AddComponent<LayoutElement>();
            rowSize.minHeight = rowSize.preferredHeight = NoticeSheetHeight;
            RectTransform sheet = UiFactory.Child(row, "Hoja");
            Image image = sheet.gameObject.AddComponent<Image>();
            image.sprite = Straight;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>Alto del logo de la app arriba de un aviso (el sello de los avisos, idea 13 de los logos).</summary>
        private const int NoticeLogo = 56;

        /// <summary>
        /// La tarjeta de un aviso: franja con el color de la app y su nombre escrito, o su logo si lo
        /// tiene (<paramref name="logoId"/>); lo que dice y la cruz.
        /// </summary>
        private static RectTransform NoticeCard(Transform parent, Color app, string head, System.Action<RectTransform> fillWords,
            string closeLabel, UnityAction onTap, UnityAction onClose, string? logoId = null)
        {
            RectTransform card = UiFactory.Child(parent, "Aviso");
            Image back = card.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = Theme.NoticeCard;
            HorizontalLayoutGroup layout = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(logoId != null ? 34 : 0, 8, 0, 0);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            if (logoId == null)
            {
                RectTransform stripe = UiFactory.Child(card, "Color de la app");
                Image stripeImage = stripe.gameObject.AddComponent<Image>();
                stripeImage.color = app;
                stripeImage.raycastTarget = false;
                LayoutElement stripeSize = stripe.gameObject.AddComponent<LayoutElement>();
                stripeSize.minWidth = stripeSize.preferredWidth = 12;
            }

            RectTransform words = Stack(card, "Qué dice", 4);
            words.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 20, 22);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Transform headHolder = words;
            if (logoId != null)
            {
                // El logo de la app manda (idea 13 de los logos): al lado, de quién o cuántos son.
                RectTransform headRow = Line(words, "Logo y de quién");
                headRow.GetComponent<HorizontalLayoutGroup>().spacing = 14;
                AppLogo(headRow, logoId, NoticeLogo);
                headHolder = headRow;
            }

            if (head.Length > 0)
            {
                TextMeshProUGUI name = UiFactory.Label(headHolder, head, TextSize.Note, Theme.MutedInk, FontStyles.UpperCase | FontStyles.Bold, Face.Mono);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.overflowMode = TextOverflowModes.Ellipsis;
                if (headHolder != words)
                {
                    name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                }
            }

            fillWords(words);

            UnityEngine.UI.Button open = card.gameObject.AddComponent<UnityEngine.UI.Button>();
            open.targetGraphic = back;
            open.onClick.AddListener(onTap);

            RectTransform cross = UiFactory.Child(card, closeLabel);
            Image crossBack = cross.gameObject.AddComponent<Image>();
            crossBack.color = Color.clear;
            LayoutElement crossSize = cross.gameObject.AddComponent<LayoutElement>();
            crossSize.minWidth = crossSize.preferredWidth = TouchHeight;
            crossSize.minHeight = TouchHeight;
            crossSize.flexibleHeight = 0;
            TextMeshProUGUI mark = UiFactory.Label(cross, "×", TextSize.BigTitle, Theme.MutedInk);
            mark.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(mark.rectTransform);
            UnityEngine.UI.Button close = cross.gameObject.AddComponent<UnityEngine.UI.Button>();
            close.targetGraphic = crossBack;
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(onClose);
            return card;
        }

        // ─── Lo que te mueve (D15-5, ideas 11 y 18) ───

        /// <summary>
        /// Una fila que se desliza de lado (asoma lo siguiente para que se note que hay más), dentro
        /// de una pantalla que se desliza hacia abajo. Devuelve donde van las cosas de la fila.
        /// </summary>
        public static RectTransform SideRow(Transform parent, float height, int spacing)
        {
            RectTransform view = UiFactory.Child(parent, "Fila que se desliza");
            // Su alto no se aprieta aunque falte espacio: si no, las fichas se cortan encima de las barras.
            LayoutElement rowSize = view.gameObject.AddComponent<LayoutElement>();
            rowSize.minHeight = rowSize.preferredHeight = height;
            view.gameObject.AddComponent<Image>().color = Color.clear;
            SideScroll scroll = view.gameObject.AddComponent<SideScroll>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = UiFactory.Child(view, "Vista");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UiFactory.Child(viewport, "Fila");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>
        /// La flecha de lo que sube o baja: un triángulo hacia arriba (bueno) o hacia abajo (malo),
        /// en verde o rojo. La forma dice la dirección, así el color nunca va solo.
        /// </summary>
        public static Pointer Arrow(Transform parent, bool up, Color color, float size)
        {
            RectTransform box = UiFactory.Child(parent, up ? "Sube" : "Baja");
            Pointer pointer = box.gameObject.AddComponent<Pointer>();
            pointer.Up = up;
            pointer.color = color;
            pointer.raycastTarget = false;
            LayoutElement fit = box.gameObject.AddComponent<LayoutElement>();
            fit.minWidth = fit.preferredWidth = size;
            fit.minHeight = fit.preferredHeight = size * 0.8f;
            return pointer;
        }

        /// <summary>
        /// Una tendencia en una línea (idea 22 de Dinero): la flecha de hacia dónde fue, la frase que
        /// lo dice con palabras ("gastaste 12 % más") y abajo una nota apagada (lo que más cambió).
        /// La flecha hacia arriba va en rojo si subir es malo (gastar más) y en verde si es bueno; sin
        /// cambio no lleva flecha. La frase siempre dice "más" o "menos": el color nunca va solo.
        /// </summary>
        /// <param name="direction">1 sube, -1 baja, 0 igual.</param>
        /// <param name="upIsBad">Si subir es lo malo (los gastos) y no lo bueno (los ahorros).</param>
        public static RectTransform Trend(Transform parent, int direction, bool upIsBad, string sentence, string? note)
        {
            RectTransform block = Stack(parent, "Tendencia", 6);
            RectTransform line = Line(block, "Flecha y frase");
            line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            if (direction != 0)
            {
                bool bad = (direction > 0) == upIsBad;
                Arrow(line, direction > 0, bad ? Theme.Bad : Theme.Good, TrendArrowSize);
            }

            TextMeshProUGUI text = UiFactory.Label(line, sentence, TextSize.Body, Theme.Ink, FontStyles.Bold);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(block, note!, TextSize.Note, Theme.MutedInk);
            }

            return block;
        }

        /// <summary>Tamaño de la flecha de una tendencia.</summary>
        private const float TrendArrowSize = 26f;

        /// <summary>
        /// Una ficha de estado (idea 11): la flecha, su nombre y lo principal que hace
        /// ("Hijos chicos en casa · −energía"). Toda la ficha se toca y abre de dónde viene.
        /// </summary>
        public static RectTransform StatusChip(Transform parent, string title, string effect, bool good, UnityAction onClick)
        {
            RectTransform chip = UiFactory.Child(parent, "Ficha de estado");
            Image back = UiFactory.RoundedImage(chip.gameObject, Theme.StatusChip);
            HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 30, 14, 14);
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Arrow(chip, good, good ? Theme.Good : Theme.Bad, 26f);
            TextMeshProUGUI name = UiFactory.Label(chip, title, TextSize.Note, Theme.Ink, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI what = UiFactory.Label(chip, effect, TextSize.Note, good ? Theme.Good : Theme.Bad, FontStyles.Normal, Face.Mono);
            what.textWrappingMode = TextWrappingModes.NoWrap;

            UnityEngine.UI.Button button = chip.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
            chip.gameObject.AddComponent<LayoutElement>().minHeight = TouchHeight;
            return chip;
        }

        /// <summary>
        /// La ficha de expediente de un estado (idea 11), en papel: su nombre, de qué viene, cuánto
        /// lleva, cómo se va y lo que te hace (una línea por barra, con su flecha), y abajo de qué
        /// expediente es. Todo impreso y legible: nada de letra a mano en textos largos.
        /// </summary>
        public static RectTransform StatusCard(Transform parent, string title, IEnumerable<(string Label, string Value)> lines,
            string effectsLabel, IEnumerable<(string Text, bool Good)> effects, string foot)
        {
            RectTransform card = UiFactory.Child(parent, "Ficha del estado");
            Image paper = card.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 26, 26);
            layout.spacing = 12;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            UiFactory.Label(card, title, TextSize.Emphasis, Theme.PaperInk, FontStyles.Normal, Face.Title);
            foreach ((string label, string value) in lines)
            {
                if (value.Length == 0)
                {
                    continue;
                }

                RectTransform pair = Stack(card, label, 2);
                UiFactory.Label(pair, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
                UiFactory.Label(pair, value, TextSize.Body, Theme.PaperInk);
            }

            RectTransform does = Stack(card, effectsLabel, 4);
            UiFactory.Label(does, effectsLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.UpperCase, Face.Mono);
            foreach ((string text, bool good) in effects)
            {
                RectTransform line = Line(does, text);
                line.GetComponent<HorizontalLayoutGroup>().spacing = 14;
                Arrow(line, good, good ? Theme.GoodPaperInk : Theme.BadPaperInk, 24f);
                UiFactory.Label(line, text, TextSize.Body, good ? Theme.GoodPaperInk : Theme.BadPaperInk, FontStyles.Bold);
            }

            RectTransform rule = UiFactory.Child(card, "Corte");
            Image cut = rule.gameObject.AddComponent<Image>();
            cut.color = Theme.PaperRule;
            cut.raycastTarget = false;
            rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
            UiFactory.Label(card, foot, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            return card;
        }

        /// <summary>
        /// Antes y ahora de una foto (D8-3b parte 3, idea 15): las dos fotos encima, con una raya
        /// amarilla que se arrastra (o se toca donde quieras) para ver más de una o de la otra. A la
        /// izquierda de la raya se ve el antes y a la derecha el ahora, cada lado con su palabra.
        /// </summary>
        public static RectTransform BeforeAfter(Transform parent, Texture before, Texture after, string beforeLabel, string afterLabel, int height)
        {
            RectTransform frame = UiFactory.Child(parent, "Antes y ahora");
            frame.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            RectTransform left = UiFactory.Child(frame, "Antes");
            UiFactory.Stretch(left);
            RawImage beforeImage = left.gameObject.AddComponent<RawImage>();
            beforeImage.texture = before;
            beforeImage.raycastTarget = false;

            RectTransform right = UiFactory.Child(frame, "Ahora");
            UiFactory.Stretch(right);
            RawImage afterImage = right.gameObject.AddComponent<RawImage>();
            afterImage.texture = after;
            afterImage.raycastTarget = false;

            RectTransform rail = UiFactory.Child(frame, "Raya");
            UiFactory.Stretch(rail);
            Slider slider = rail.gameObject.AddComponent<Slider>();
            Image touch = rail.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            RectTransform area = UiFactory.Child(rail, "Recorrido");
            UiFactory.Stretch(area);
            RectTransform handle = UiFactory.Child(area, "Manilla");
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(BeforeAfterLine, 0f);
            Image line = handle.gameObject.AddComponent<Image>();
            line.color = Theme.Accent;
            RectTransform knob = UiFactory.Child(handle, "Perilla");
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(TouchHeight, TouchHeight);
            UiFactory.RoundedImage(knob.gameObject, Theme.Accent);
            TextMeshProUGUI arrows = UiFactory.Label(knob, "‹ ›", TextSize.Body, Theme.AccentText, FontStyles.Bold);
            UiFactory.Stretch((RectTransform)arrows.transform);
            arrows.alignment = TextAlignmentOptions.Center;
            slider.targetGraphic = line;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            void Show(float split)
            {
                right.anchorMin = new Vector2(split, 0f);
                afterImage.uvRect = new Rect(split, 0f, 1f - split, 1f);
            }

            slider.onValueChanged.AddListener(Show);
            slider.value = 0.5f;
            Show(0.5f);

            Corner(frame, beforeLabel, 0f, Theme.BrandInk);
            Corner(frame, afterLabel, 1f, Theme.Accent);
            return frame;
        }

        /// <summary>La palabra de un lado de <see cref="BeforeAfter"/>, en su esquina de arriba sobre un fondo oscuro.</summary>
        private static void Corner(RectTransform frame, string text, float side, Color ink)
        {
            RectTransform tag = UiFactory.Child(frame, text);
            tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(side, 1f);
            tag.anchoredPosition = new Vector2(side == 0f ? 12f : -12f, -12f);
            Image back = tag.gameObject.AddComponent<Image>();
            back.color = Theme.PhotoTag;
            back.raycastTarget = false;
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UiFactory.Label(tag, text, TextSize.Note, ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono).raycastTarget = false;
        }

        /// <summary>
        /// Las fichas de lo que puedes y no puedes hacer (D8-3b parte 3, ideas 9 y 17), dos por fila.
        /// Cada una con su marca y su borde: ✓ verde lo que puedes, × roja y tachada lo que no, ↺
        /// amarilla lo que volviste a poder gracias a algo que conseguiste. Nunca solo el color.
        /// </summary>
        /// <param name="chips">Cada ficha con su tipo: 0 puedes, 1 no puedes, 2 volviste a poder.</param>
        public static RectTransform AbilityChips(Transform parent, IReadOnlyList<(string Label, int Kind)> chips, bool onPaper = false)
        {
            RectTransform column = Stack(parent, "Fichas", 10);
            RectTransform? row = null;
            for (int i = 0; i < chips.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = Line(column, "Fila de fichas");
                    HorizontalLayoutGroup rowLayout = row.GetComponent<HorizontalLayoutGroup>();
                    rowLayout.spacing = 10;
                    rowLayout.childForceExpandWidth = true;
                }

                (string label, int kind) = chips[i];
                // Sobre papel beige (D8-E2c: tus cuidados en el reclamo y en tus escudos) van las tintas del papel, para que se lean.
                Color ink = onPaper
                    ? (kind == 0 ? Theme.GoodPaperInk : kind == 1 ? Theme.BadPaperInk : Theme.PaperInk)
                    : (kind == 0 ? Theme.Good : kind == 1 ? Theme.Bad : Theme.YoursInk);
                RectTransform chip = UiFactory.Child(row!, "Ficha");
                Image border = chip.gameObject.AddComponent<Image>();
                border.sprite = Frame;
                border.type = Image.Type.Sliced;
                border.color = ink;
                border.raycastTarget = false;
                HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(20, 20, 14, 14);
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                LayoutElement size = chip.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = 1;
                size.flexibleWidth = 1;
                size.minHeight = TouchHeight;
                layout.spacing = 10;
                layout.childForceExpandWidth = false;

                // La marca va en la letra de máquina, la única de las nuestras que trae ✓, × y ↺.
                string mark = kind == 0 ? "✓" : kind == 1 ? "×" : "↺";
                Color markInk = onPaper ? (kind == 1 ? Theme.PaperMutedInk : Theme.PaperInk) : kind == 1 ? Theme.MutedInk : Theme.Ink;
                TextMeshProUGUI sign = UiFactory.Label(chip, mark, TextSize.Note, markInk, FontStyles.Bold, Face.Mono);
                sign.raycastTarget = false;
                sign.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
                FontStyles style = kind == 1 ? FontStyles.Strikethrough : FontStyles.Bold;
                TextMeshProUGUI words = UiFactory.Label(chip, label, TextSize.Note, markInk, style);
                words.raycastTarget = false;
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return column;
        }

        /// <summary>
        /// Por qué te pasó (enfermedades comunes, parte 1): una ficha por causa que nombra la médica,
        /// con ▲ y borde rojo lo que subió el riesgo, y ✓ con borde verde lo que estaba bien. La marca va
        /// con la letra de máquina y el texto siempre se lee: el color nunca va solo.
        /// </summary>
        public static RectTransform CauseList(Transform parent, IReadOnlyList<(string Text, bool Up)> causes)
        {
            RectTransform column = Stack(parent, "Causas", 10);
            foreach ((string text, bool up) in causes)
            {
                RectTransform chip = UiFactory.Child(column, "Causa");
                Image border = chip.gameObject.AddComponent<Image>();
                border.sprite = Frame;
                border.type = Image.Type.Sliced;
                border.color = up ? Theme.Bad : Theme.Good;
                border.raycastTarget = false;
                HorizontalLayoutGroup layout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(20, 20, 14, 14);
                layout.spacing = 12;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                chip.gameObject.AddComponent<LayoutElement>().minHeight = TouchHeight;
                TextMeshProUGUI sign = UiFactory.Label(chip, up ? "▲" : "✓", TextSize.Note, up ? Theme.Bad : Theme.Good, FontStyles.Bold, Face.Mono);
                sign.raycastTarget = false;
                TextMeshProUGUI words = UiFactory.Label(chip, text, TextSize.Body, up ? Theme.Ink : Theme.MutedInk);
                words.raycastTarget = false;
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            return column;
        }

        internal static RectTransform Stack(Transform parent, string name, int spacing)
        {
            RectTransform column = UiFactory.Child(parent, name);
            VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return column;
        }

        /// <summary>Una fila horizontal sin fondo: lo de la izquierda se estira y lo de la derecha queda entero.</summary>
        internal static RectTransform Line(Transform parent, string name)
        {
            RectTransform line = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            return line;
        }

        private static RectTransform RuleOf(Transform parent, Color color, int thickness)
        {
            RectTransform rule = UiFactory.Child(parent, "Linea");
            Image image = rule.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = thickness;
            return rule;
        }

        /// <summary>Un texto de la derecha (un monto, una fecha) no se corta en dos líneas: pide su ancho entero.</summary>
        private static void KeepWhole(TextMeshProUGUI label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement size = label.gameObject.AddComponent<LayoutElement>();
            size.minWidth = label.GetPreferredValues(label.text).x;
        }

        /// <summary>Rectángulo blanco casi recto (el botón amarillo y el fondo del timbre).</summary>
        private static Sprite Straight => _straight ??= MakeBox(ButtonCorner, 0);

        /// <summary>Solo el borde de un rectángulo casi recto (los botones sin relleno y el timbre).</summary>
        public static Sprite Frame => _frame ??= MakeBox(ButtonCorner, BorderWidth);

        /// <summary>Un puntito de la trama, para repetirlo sobre toda la foto.</summary>
        /// <summary>Una línea de cuaderno: una raya fina abajo de un renglón alto, que se repite.</summary>
        private static Sprite Ruled
        {
            get
            {
                if (_ruled != null)
                {
                    return _ruled;
                }

                var texture = new Texture2D(4, RuleSpacing, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color32[4 * RuleSpacing];
                for (int y = 0; y < RuleSpacing; y++)
                {
                    byte alpha = y < RuleWidth ? (byte)255 : (byte)0;
                    for (int x = 0; x < 4; x++)
                    {
                        pixels[y * 4 + x] = new Color32(255, 255, 255, alpha);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                _ruled = Sprite.Create(texture, new Rect(0, 0, 4, RuleSpacing), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                return _ruled;
            }
        }

        private static Sprite Dots
        {
            get
            {
                if (_dots != null)
                {
                    return _dots;
                }

                var texture = new Texture2D(DotSpacing, DotSpacing, TextureFormat.RGBA32, false);
                texture.wrapMode = TextureWrapMode.Repeat;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color32[DotSpacing * DotSpacing];
                float center = DotSpacing / 2f;
                float radius = DotSpacing * 0.22f;
                for (int y = 0; y < DotSpacing; y++)
                {
                    for (int x = 0; x < DotSpacing; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                        byte alpha = (byte)(Mathf.Clamp01(radius - distance + 0.5f) * 255f);
                        pixels[y * DotSpacing + x] = new Color32(255, 255, 255, alpha);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                _dots = Sprite.Create(texture, new Rect(0, 0, DotSpacing, DotSpacing), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                return _dots;
            }
        }

        /// <summary>
        /// El material que pasa una foto a blanco y negro (Resources/Shaders/FotoDelPasado.shader).
        /// Si falta, la foto del pasado queda a color, pero con su trama.
        /// </summary>
        private static Material? PastMaterial
        {
            get
            {
                if (_pastMaterialTried)
                {
                    return _pastMaterial;
                }

                _pastMaterialTried = true;
                Shader? shader = Resources.Load<Shader>("Shaders/FotoDelPasado");
                if (shader == null)
                {
                    Debug.LogWarning("Falta Resources/Shaders/FotoDelPasado.shader: las fotos del pasado quedan a color.");
                    return null;
                }

                _pastMaterial = new Material(shader) { name = "Foto del pasado" };
                return _pastMaterial;
            }
        }

        /// <summary>
        /// Rectángulo blanco dibujado por código, "9-slice" (las esquinas no se deforman):
        /// relleno si <paramref name="ring"/> es 0, o solo un borde de ese grosor.
        /// </summary>
        private static Sprite MakeBox(int corner, int ring)
        {
            int edge = Mathf.Max(corner, ring) + 1;
            int size = edge * 2 + 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float outside = Coverage(x, y, size, 0f, corner);
                    float inside = ring > 0 ? Coverage(x, y, size, ring, Mathf.Max(corner - ring, 0)) : 0f;
                    byte alpha = (byte)(Mathf.Clamp01(outside - inside) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            var border = new Vector4(edge, edge, edge, edge);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Cuánto cubre un píxel un rectángulo redondeado metido <paramref name="inset"/> hacia adentro (0 a 1, con borde suave).</summary>
        private static float Coverage(int x, int y, int size, float inset, float radius)
        {
            float px = x + 0.5f;
            float py = y + 0.5f;
            float min = inset;
            float max = size - inset;
            if (px < min || px > max || py < min || py > max)
            {
                return Mathf.Clamp01(Mathf.Min(Mathf.Min(px - min, max - px), Mathf.Min(py - min, max - py)) + 0.5f);
            }

            float cx = Mathf.Clamp(px, min + radius, max - radius);
            float cy = Mathf.Clamp(py, min + radius, max - radius);
            float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            float toEdge = Mathf.Min(Mathf.Min(px - min, max - px), Mathf.Min(py - min, max - py));
            return radius > 0f && distance > 0f ? Mathf.Clamp01(radius - distance + 0.5f) : Mathf.Clamp01(toEdge + 0.5f);
        }

        // ─── Escena en video (portada del menú, P4e) ───

        /// <summary>
        /// Una escena de la portada: la imagen quieta de Resources/<paramref name="still"/> y, encima,
        /// su video en bucle (Resources/<paramref name="clip"/>, hecho en Blender con
        /// tools/blender/menu). El video aparece recién cuando está listo, así nunca se ve negro.
        /// Con el movimiento apagado (<see cref="Moves.Enabled"/>) queda solo la imagen quieta.
        /// Las dos llenan el espacio sin estirarse; <paramref name="focusY"/> dice qué parte del
        /// alto queda a la vista (0 abajo, 1 arriba). La leyenda va en una esquina, en letra de máquina.
        /// </summary>
        public static RectTransform LoopingScene(Transform parent, string still, string clip, float focusY, string caption, bool captionBottomRight, long startFrame = 0)
        {
            RectTransform rect = UiFactory.Child(parent, "Escena");
            rect.gameObject.AddComponent<RectMask2D>();
            Image back = rect.gameObject.AddComponent<Image>();
            back.color = Theme.PhotoEmpty;
            back.raycastTarget = false;

            Texture2D? picture = Resources.Load<Texture2D>(still);
            RawImage stillImage = CoverImage(rect, "Imagen quieta", picture, focusY);

            VideoClip? video = Moves.Enabled ? Resources.Load<VideoClip>(clip) : null;
            if (video != null && Application.isPlaying)
            {
                var texture = new RenderTexture((int)video.width, (int)video.height, 0);
                RawImage moving = CoverImage(rect, "Video", texture, focusY);
                moving.enabled = false;
                VideoPlayer player = moving.gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.VideoClip;
                player.clip = video;
                player.isLooping = true;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.targetTexture = texture;
                player.prepareCompleted += ready =>
                {
                    // El video parte en el mismo cuadro que la imagen quieta: no se nota el cambio.
                    ready.frame = startFrame;
                    moving.enabled = true;
                    ready.Play();
                };
                player.Prepare();
                stillImage.gameObject.SetActive(true);
            }

            if (caption.Length == 0)
            {
                return rect;
            }

            RectTransform tag = UiFactory.Child(rect, "Leyenda");
            Vector2 corner = captionBottomRight ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
            tag.anchorMin = tag.anchorMax = tag.pivot = corner;
            tag.anchoredPosition = captionBottomRight ? new Vector2(-36f, 32f) : new Vector2(36f, -36f);
            tag.gameObject.AddComponent<Image>().color = Theme.StampBack;
            HorizontalLayoutGroup pad = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            pad.padding = new RectOffset(20, 20, 10, 10);
            pad.childControlWidth = true;
            pad.childControlHeight = true;
            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI text = UiFactory.Label(tag, caption, TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return rect;
        }

        private static RawImage CoverImage(RectTransform parent, string name, Texture? picture, float focusY)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            UiFactory.Stretch(rect);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.texture = picture;
            image.color = picture == null ? Theme.PhotoEmpty : Color.white;
            image.raycastTarget = false;
            CoverCrop crop = rect.gameObject.AddComponent<CoverCrop>();
            crop.SourceAspect = picture != null && picture.height > 0 ? (float)picture.width / picture.height : 1f;
            crop.FocusY = focusY;
            return image;
        }

        // ─── Ficha de Nueva vida (P4b, la ficha del Registro Civil) ───

        /// <summary>
        /// La cabecera de la ficha de Nueva vida, sobre Pacífico: el botón Volver a la izquierda y,
        /// a la derecha, una barrita por paso (amarilla la hecha y la de ahora) con "2 de 3".
        /// </summary>
        public static RectTransform BirthSteps(Transform parent, int step, int total, string label, string backHint, UnityAction onBack)
        {
            RectTransform bar = Line(parent, "Pasos");
            bar.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            RectTransform back = UiFactory.Child(bar, "Volver");
            Image backImage = back.gameObject.AddComponent<Image>();
            backImage.sprite = Straight;
            backImage.type = Image.Type.Sliced;
            backImage.color = Theme.BrandBack;
            UnityEngine.UI.Button button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = backImage;
            button.onClick.AddListener(onBack);
            LayoutElement backSize = back.gameObject.AddComponent<LayoutElement>();
            backSize.minWidth = backSize.preferredWidth = ButtonHeight;
            backSize.minHeight = backSize.preferredHeight = ButtonHeight;
            TextMeshProUGUI arrow = UiFactory.Label(back, "‹", TextSize.BigTitle, Theme.BrandInk, FontStyles.Bold);
            UiFactory.Stretch(arrow.rectTransform);
            arrow.alignment = TextAlignmentOptions.Center;
            back.name = "Volver: " + backHint;

            RectTransform gap = UiFactory.Child(bar, "Espacio");
            gap.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            for (int i = 1; i <= total; i++)
            {
                RectTransform pill = UiFactory.Child(bar, "Paso " + i);
                Image fill = pill.gameObject.AddComponent<Image>();
                fill.sprite = Straight;
                fill.type = Image.Type.Sliced;
                fill.color = i <= step ? Theme.Accent : Theme.BirthStepNext;
                fill.raycastTarget = false;
                LayoutElement size = pill.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 64;
                size.minHeight = size.preferredHeight = 20;
            }

            TextMeshProUGUI count = UiFactory.Label(bar, label, TextSize.Note, Theme.BrandInk, FontStyles.Normal, Face.Mono);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            return bar;
        }

        /// <summary>
        /// La ficha de papel beige de Nueva vida, un poco girada como una hoja sobre la mesa: arriba
        /// el registro y el mes en letra de máquina, el título grande y las filas de lo que ya se
        /// sabe (dato a la izquierda, valor a la derecha). Devuelve la columna donde van las opciones.
        /// </summary>
        public static RectTransform BirthSheet(Transform parent, string registry, string month, string title, IEnumerable<(string Label, string Value)> rows)
        {
            RectTransform sheet = Stack(parent, "Ficha", 32);
            Image paper = sheet.gameObject.AddComponent<Image>();
            paper.sprite = Straight;
            paper.type = Image.Type.Sliced;
            paper.color = Theme.Paper;
            paper.raycastTarget = false;
            Shadow shadow = sheet.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Theme.Shade;
            shadow.effectDistance = new Vector2(0f, -24f);
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 48, 40);
            sheet.localEulerAngles = new Vector3(0f, 0f, -0.6f);

            RectTransform top = Line(sheet, "Registro");
            TextMeshProUGUI left = UiFactory.Label(top, registry, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            left.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(top, month, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;

            UiFactory.Label(sheet, title, TextSize.ScreenTitle, Theme.PaperInk, FontStyles.Normal, Face.Title);

            RectTransform lines = Stack(sheet, "Filas", 0);
            foreach ((string label, string value) in rows)
            {
                RectTransform row = Line(lines, label);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 14, 14);
                TextMeshProUGUI name = UiFactory.Label(row, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                TextMeshProUGUI text = UiFactory.Label(row, value, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Body);
                text.alignment = TextAlignmentOptions.Right;
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                RuleOf(lines, Theme.PaperRule, 2);
            }

            return Stack(sheet, "Opciones", 16);
        }

        /// <summary>
        /// Una opción de la ficha de Nueva vida: su foto 3D pegada a la izquierda y, a la derecha, el
        /// timbre con su nombre (Pacífico y grueso si está elegida; gris y delgado si no) y una línea
        /// corta. La elegida además lleva el papel más claro y la palabra "Elegida": el color nunca
        /// va solo. Si todavía no existe (<paramref name="available"/> falso) se ve apagada, dice que
        /// llega pronto y no se puede tocar.
        /// </summary>
        public static RectTransform BirthOption(Transform parent, Texture? picture, string title, string line, string? chosenWord,
            bool available, float turn, UnityAction onClick)
        {
            bool chosen = chosenWord != null;
            RectTransform option = Line(parent, title);
            HorizontalLayoutGroup layout = option.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 32;
            Image back = option.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = chosen ? Theme.BirthChosen : Color.clear;
            if (available)
            {
                UnityEngine.UI.Button button = option.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = back;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(onClick);
            }
            else
            {
                CanvasGroup faded = option.gameObject.AddComponent<CanvasGroup>();
                faded.alpha = 0.55f;
            }

            RectTransform frame = UiFactory.Child(option, "Foto");
            Image edge = frame.gameObject.AddComponent<Image>();
            edge.sprite = Straight;
            edge.type = Image.Type.Sliced;
            edge.color = Theme.BirthPhotoEdge;
            edge.raycastTarget = false;
            LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
            frameSize.minWidth = frameSize.preferredWidth = 300;
            frameSize.minHeight = frameSize.preferredHeight = 300;
            RectTransform holder = UiFactory.Child(frame, "Recorte");
            UiFactory.Stretch(holder);
            holder.offsetMin = new Vector2(8f, 8f);
            holder.offsetMax = new Vector2(-8f, -8f);
            holder.gameObject.AddComponent<RectMask2D>();
            CoverImage(holder, "Imagen", picture, 0.5f);

            RectTransform words = Stack(option, "Texto", 20);
            words.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            words.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform stamp = UiFactory.Child(words, "Timbre");
            stamp.localEulerAngles = new Vector3(0f, 0f, turn);
            Image fill = stamp.gameObject.AddComponent<Image>();
            fill.sprite = Straight;
            fill.type = Image.Type.Sliced;
            fill.color = chosen ? Theme.BirthStampFill : Color.clear;
            fill.raycastTarget = false;
            RectTransform border = UiFactory.Child(stamp, "Borde");
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(border);
            Image line1 = border.gameObject.AddComponent<Image>();
            line1.sprite = Frame;
            line1.type = Image.Type.Sliced;
            line1.fillCenter = false;
            line1.color = chosen ? Theme.Brand : Theme.PaperFaded;
            line1.raycastTarget = false;
            HorizontalLayoutGroup pad = stamp.gameObject.AddComponent<HorizontalLayoutGroup>();
            pad.padding = new RectOffset(32, 32, 0, 0);
            pad.childControlWidth = true;
            pad.childControlHeight = true;
            pad.childForceExpandWidth = false;
            pad.childForceExpandHeight = false;
            pad.childAlignment = TextAnchor.MiddleLeft;
            // Alto fijo de botón: el timbre no se estira con el alto de la foto.
            LayoutElement stampSize = stamp.gameObject.AddComponent<LayoutElement>();
            stampSize.minHeight = stampSize.preferredHeight = ButtonHeight;
            stampSize.flexibleHeight = 0;
            TextMeshProUGUI name = UiFactory.Label(stamp, title, TextSize.Emphasis, chosen ? Theme.Brand : Theme.PaperMutedInk, FontStyles.UpperCase, Face.Title);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.alignment = TextAlignmentOptions.MidlineLeft;

            UiFactory.Label(words, line, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Body);
            if (chosen)
            {
                UiFactory.Label(words, "✓ " + chosenWord, TextSize.Note, Theme.Brand, FontStyles.Bold, Face.Mono);
            }

            return option;
        }

        /// <summary>
        /// Una fila de la ficha de Crear tu vida: el dato y lo elegido (se toca para elegir de una
        /// lista), una nota corta si la hay y, a la derecha, el dado que lo deja al azar.
        /// </summary>
        public static RectTransform BirthFieldRow(Transform parent, string label, string value, string note, string diceHint, UnityAction onPick, UnityAction onDice)
        {
            RectTransform row = Line(parent, label);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 10, 10);

            RectTransform pick = Stack(row, "Elegir " + label, 2);
            LayoutElement pickSize = pick.gameObject.AddComponent<LayoutElement>();
            pickSize.flexibleWidth = 1;
            pickSize.minHeight = ButtonHeight - 20;
            Image touch = pick.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            UnityEngine.UI.Button pickButton = pick.gameObject.AddComponent<UnityEngine.UI.Button>();
            pickButton.targetGraphic = touch;
            pickButton.transition = Selectable.Transition.None;
            pickButton.onClick.AddListener(onPick);
            UiFactory.Label(pick, label, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            UiFactory.Label(pick, value, TextSize.Body, Theme.PaperInk, FontStyles.Bold, Face.Body);
            if (!string.IsNullOrEmpty(note))
            {
                UiFactory.Label(pick, note, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Body);
            }

            RectTransform dice = UiFactory.Child(row, diceHint);
            Image frame = dice.gameObject.AddComponent<Image>();
            frame.sprite = Frame;
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.color = Theme.Brand;
            UnityEngine.UI.Button diceButton = dice.gameObject.AddComponent<UnityEngine.UI.Button>();
            diceButton.targetGraphic = frame;
            diceButton.onClick.AddListener(onDice);
            LayoutElement diceSize = dice.gameObject.AddComponent<LayoutElement>();
            diceSize.minWidth = diceSize.preferredWidth = ButtonHeight;
            diceSize.minHeight = diceSize.preferredHeight = ButtonHeight;
            Image icon = Icons.Place(dice, Icons.Dice, 64, Theme.Brand);
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;

            RuleOf(parent, Theme.PaperRule, 2);
            return row;
        }

        /// <summary>
        /// Una opción de la lista que se abre al tocar una fila de Crear tu vida, sobre el papel: la
        /// elegida va con el papel más claro y "✓" delante (el color nunca va solo).
        /// </summary>
        public static RectTransform BirthPickRow(Transform parent, string label, bool chosen, UnityAction onClick)
        {
            RectTransform row = Line(parent, label);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 0, 0);
            Image back = row.gameObject.AddComponent<Image>();
            back.sprite = Straight;
            back.type = Image.Type.Sliced;
            back.color = chosen ? Theme.BirthChosen : Color.clear;
            UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            LayoutElement size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = ButtonHeight;
            TextMeshProUGUI text = UiFactory.Label(row, (chosen ? "✓ " : string.Empty) + label, TextSize.Body, chosen ? Theme.Brand : Theme.PaperInk,
                chosen ? FontStyles.Bold : FontStyles.Normal, Face.Body);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return row;
        }
    }
}
