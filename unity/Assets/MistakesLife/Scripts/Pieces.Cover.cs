#nullable enable

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las piezas de la entrada del juego (bocetos A, elegidos por Isaias el 27-12-2026): el barrio en 3D partido
    /// en diagonal, el nombre inclinado, la tarjeta de abajo y los tres íconos. Las usan la primera vez y el menú.
    /// </summary>
    public static partial class Pieces
    {
        /// <summary>Cuadro del video de la portada que se usa como imagen quieta (con "Menos movimiento" se ve solo ese).</summary>
        private const long CoverStillFrame = 179;

        /// <summary>Dónde se cortan las dos vidas, contando desde abajo (1 es el borde de arriba).</summary>
        public const float CoverCut = 0.49f;

        /// <summary>El corte del menú, donde la tarjeta tiene un botón y los tres íconos.</summary>
        public const float CoverCutMenu = 0.53f;

        /// <summary>El corte más arriba, para cuando la tarjeta de abajo es alta.</summary>
        public const float CoverCutHigh = 0.65f;

        private const float CoverSlant = 210f;
        private const float LogoTurn = 11f;

        /// <summary>Si el nombre ya entró con su golpe: pasa una sola vez cada vez que se abre el juego.</summary>
        private static bool _logoLanded;

        /// <summary>
        /// Las dos vidas en 3D a pantalla completa, partidas en diagonal, con el nombre del juego en el corte. La
        /// primera vez las dos mitades chocan y el nombre cae con su propio sonido (idea 71).
        /// </summary>
        public static void SplitCover(RectTransform layer, float cut, string first, string second)
        {
            RectTransform scene = UiFactory.Child(layer, "Dos vidas");
            scene.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(scene);
            scene.gameObject.AddComponent<FullBleed>();
            scene.gameObject.AddComponent<RectMask2D>();

            RectTransform above = LoopingScene(scene, "Menu/arriba", "Menu/arriba_video", 0.38f, string.Empty, false, CoverStillFrame);
            Between(above, cut, 1f, CoverSlant / 2f);

            // La línea Pacífico entre las dos: el mismo corte, un poco más arriba.
            RectTransform lower = UiFactory.Child(scene, "Abajo");
            Between(lower, 0f, cut, 0f);
            RectTransform line = UiFactory.Child(lower, "Corte");
            UiFactory.Stretch(line);
            line.offsetMax = new Vector2(0f, (CoverSlant / 2f) + 34f);
            Slanted(line, Theme.Brand);
            RectTransform window = UiFactory.Child(lower, "Ventana");
            UiFactory.Stretch(window);
            window.offsetMax = new Vector2(0f, CoverSlant / 2f);
            Slanted(window, Color.white);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform below = LoopingScene(window, "Menu/abajo", "Menu/abajo_video", 0.28f, string.Empty, true, CoverStillFrame);
            UiFactory.Stretch(below);

            RectTransform logo = Logo(scene, first, second, cut >= CoverCutHigh ? TextSize.LogoSmall : TextSize.Logo);
            logo.anchorMin = logo.anchorMax = new Vector2(0.5f, cut);
            logo.pivot = new Vector2(0.5f, 0.5f);
            logo.anchoredPosition = Vector2.zero;
            logo.localRotation = Quaternion.Euler(0f, 0f, LogoTurn);
            if (_logoLanded || !Application.isPlaying)
            {
                return;
            }

            _logoLanded = true;
            Vector2 aboveAt = above.anchoredPosition;
            Vector2 lowerAt = lower.anchoredPosition;
            Moves.Run(scene.gameObject, 0.4f, t =>
            {
                above.anchoredPosition = aboveAt + new Vector2(0f, 700f * (1f - t));
                lower.anchoredPosition = lowerAt - new Vector2(0f, 700f * (1f - t));
            });
            CanvasGroup seen = logo.gameObject.AddComponent<CanvasGroup>();
            Moves.Run(logo.gameObject, 0.18f, t =>
            {
                seen.alpha = t;
                float scale = Mathf.Lerp(1.8f, 1f, t);
                logo.localScale = new Vector3(scale, scale, 1f);
            }, 0.35f, () => Sounds.Play(Sound.Entrance));
        }

        /// <summary>El nombre del juego en su placa Pacífico, con la segunda palabra en amarillo. No crece con la letra elegida.</summary>
        public static RectTransform Logo(Transform parent, string first, string second, int size)
        {
            RectTransform plate = UiFactory.Child(parent, "Nombre del juego");
            UiFactory.RoundedImage(plate.gameObject, Theme.Brand).raycastTarget = false;
            HorizontalLayoutGroup row = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
            int side = size * 2 / 5;
            // En chico (el menú con tu casa) la placa lleva más aire, del alto de un botón, como en el boceto.
            int air = size < TextSize.LogoSmall ? size / 2 : size / 5;
            row.padding = new RectOffset(side + (air / 4), side + (air / 4), air, air);
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            ContentSizeFitter fit = plate.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            foreach ((string word, Color ink) in new[] { (first, Color.white), (second, Theme.Accent) })
            {
                TextMeshProUGUI label = UiFactory.Label(plate, word, size, ink, FontStyles.Normal, Face.Title);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontSize = size;
                label.gameObject.name = UiFactory.FixedLabel;
            }

            return plate;
        }

        /// <summary>La tarjeta que flota abajo, sobre el 3D: una sola pregunta o un solo botón a la vez.</summary>
        public static RectTransform CoverCard(RectTransform layer)
        {
            RectTransform card = UiFactory.Column(layer, "Tarjeta", 48, 32);
            RoundedCard(card, Theme.Card);
            card.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            card.anchorMin = Vector2.zero;
            card.anchorMax = new Vector2(1f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 40f);
            card.sizeDelta = new Vector2(-72f, 0f);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return card;
        }

        /// <summary>
        /// La portada con tu casa (idea 74): la hoja de abajo con tu cara asomada. Devuelve la hoja y el hueco
        /// libre de arriba, donde se ve la casa en vivo.
        /// </summary>
        public static (RectTransform Sheet, RectTransform Hole) HomeCover(RectTransform layer, string first, string second, Texture? face, string who, bool night)
        {
            if (night)
            {
                RectTransform tint = UiFactory.Child(layer, "Noche");
                tint.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiFactory.Stretch(tint);
                tint.gameObject.AddComponent<FullBleed>();
                Image shade = tint.gameObject.AddComponent<Image>();
                shade.color = Theme.CoverNight;
                shade.raycastTarget = false;
            }

            VerticalLayoutGroup stack = layer.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            RectTransform hole = UiFactory.Child(layer, "Tu casa");
            hole.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            RectTransform logo = Logo(hole, first, second, TextSize.ScreenTitle);
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(0f, 1f);
            logo.anchoredPosition = new Vector2(44f, -55f);

            RectTransform sheet = UiFactory.Column(layer, "Hoja", 0, 32);
            sheet.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(48, 48, 0, 24);
            // El papel de la hoja sigue bajo el borde: abajo no se ven esquinas redondas ni la casa.
            RectTransform back = UiFactory.Child(sheet, "Fondo");
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(back);
            back.offsetMin = new Vector2(0f, -300f);
            RoundedCard(back, Theme.Background);

            RectTransform top = Line(sheet, "Quien eres");
            HorizontalLayoutGroup across = top.GetComponent<HorizontalLayoutGroup>();
            across.childForceExpandWidth = false;
            across.childAlignment = TextAnchor.LowerLeft;
            across.spacing = 36;
            RectTransform room = UiFactory.Child(top, "Cara");
            LayoutElement space = room.gameObject.AddComponent<LayoutElement>();
            space.minWidth = space.preferredWidth = CoverFace;
            space.minHeight = space.preferredHeight = CoverFace - CoverFaceOut;
            RectTransform photo = (RectTransform)ProfileScreen.PortraitImage(room, face, CoverFace).transform.parent.parent;
            photo.anchorMin = photo.anchorMax = photo.pivot = Vector2.zero;
            photo.anchoredPosition = Vector2.zero;
            photo.sizeDelta = new Vector2(CoverFace, CoverFace);
            TextMeshProUGUI line = UiFactory.Label(top, who, TextSize.Subtitle, Theme.MutedInk);
            line.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return (sheet, hole);
        }

        private const float CoverFace = 288f;

        /// <summary>Cuánto se asoma tu cara por encima de la hoja.</summary>
        private const float CoverFaceOut = 110f;

        /// <summary>Tres íconos iguales con su nombre, para lo que no es jugar (Tienda, Configuración, Cómo se juega).</summary>
        public static void CoverIcons(Transform parent, IEnumerable<(string Icon, string Label, UnityAction OnClick)> doors)
        {
            RectTransform bar = BottomBar(parent, doors, -1);
            bar.GetComponent<Image>().color = Color.clear;
            bar.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            foreach (TextMeshProUGUI label in bar.GetComponentsInChildren<TextMeshProUGUI>())
            {
                label.color = Theme.Ink;
                label.fontSize = Settings.Scaled(TextSize.Body);
            }

            foreach (Button door in bar.GetComponentsInChildren<Button>())
            {
                door.transform.GetChild(0).GetComponent<Image>().color = Theme.Ink;
            }
        }

        /// <summary>Un botón blanco redondeado que flota arriba a la izquierda, sobre el 3D (el idioma).</summary>
        public static void CoverPill(RectTransform layer, string text, UnityAction onClick)
        {
            RectTransform pill = UiFactory.Child(layer, text);
            RoundedCard(pill, Theme.CoverRound);
            pill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(0f, 1f);
            pill.anchoredPosition = new Vector2(44f, -55f);
            HorizontalLayoutGroup row = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(36, 40, 0, 0);
            row.spacing = 22;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandHeight = false;
            ContentSizeFitter fit = pill.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            pill.sizeDelta = new Vector2(0f, ButtonHeight);
            Button button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = pill.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            Icons.Place(pill, Icons.World, 64f, Theme.AccentText);
            UiFactory.Label(pill, text, TextSize.Subtitle, Theme.AccentText, FontStyles.Bold).textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>El botón redondo de la música, arriba a la derecha: al tocarlo se apaga o vuelve (las notas salen tachadas).</summary>
        public static void CoverMusic(RectTransform layer)
        {
            RectTransform round = UiFactory.Child(layer, "Música");
            Image back = round.gameObject.AddComponent<Image>();
            back.sprite = Icons.Get(Icons.Disc);
            back.color = Theme.CoverRound;
            round.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            round.anchorMin = round.anchorMax = round.pivot = Vector2.one;
            round.anchoredPosition = new Vector2(-44f, -55f);
            round.sizeDelta = new Vector2(ButtonHeight, ButtonHeight);
            Image note = Icons.Place(round, Settings.Music > 0 ? Icons.Music : Icons.MusicOff, 72f, Theme.AccentText);
            var at = (RectTransform)note.transform;
            at.anchorMin = at.anchorMax = at.pivot = new Vector2(0.5f, 0.5f);
            at.sizeDelta = new Vector2(72f, 72f);
            Button button = round.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                Settings.Music = Settings.Music > 0 ? 0 : MusicBack;
                note.sprite = Icons.Get(Settings.Music > 0 ? Icons.Music : Icons.MusicOff);
            });
        }

        /// <summary>Con qué volumen vuelve la música al encenderla (el que trae el juego).</summary>
        private const int MusicBack = 2;

        /// <summary>
        /// Los tres tamaños de letra, cada uno con su "Aa" de verdad. El elegido va relleno y con ✓ (no solo por color).
        /// </summary>
        public static void LetterSizes(Transform parent, IReadOnlyList<string> names, int chosen, System.Action<int> onChoose)
        {
            RectTransform row = Line(parent, "Tamanos");
            HorizontalLayoutGroup across = row.GetComponent<HorizontalLayoutGroup>();
            across.spacing = 20;
            across.childForceExpandWidth = true;
            int[] samples = { TextSize.Title, TextSize.ScreenTitle, TextSize.Cover };
            for (int i = 0; i < names.Count; i++)
            {
                int index = i;
                bool on = i == chosen;
                RectTransform cell = UiFactory.Column(row, names[i], 12, 4);
                if (on)
                {
                    Soft(cell.gameObject, Theme.LetterChosen, CoverCorner);
                }
                else
                {
                    Outlined(cell);
                }

                LayoutElement size = cell.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 216;
                size.preferredWidth = 1;
                size.flexibleWidth = 1;
                cell.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = cell.GetComponent<Image>();
                button.onClick.AddListener(() => onChoose(index));
                Color ink = on ? Theme.LetterChosenInk : Theme.Ink;
                TextMeshProUGUI sample = UiFactory.Label(cell, "Aa", samples[i], ink, FontStyles.Normal, Face.Title);
                sample.fontSize = samples[i];
                sample.gameObject.name = UiFactory.FixedLabel;
                sample.alignment = TextAlignmentOptions.Center;
                TextMeshProUGUI name = UiFactory.Label(cell, on ? "✓ " + names[i] : names[i], TextSize.Body, ink);
                name.alignment = TextAlignmentOptions.Center;
            }
        }

        /// <summary>Las esquinas de los botones de la entrada.</summary>
        private const float CoverCorner = 39f;

        /// <summary>
        /// El botón de la entrada, como en el boceto: esquinas redondas; el principal en amarillo con la letra de los
        /// títulos, el otro del color de la tarjeta con un borde fino. <paramref name="big"/>: el que manda en el menú.
        /// </summary>
        public static UnityEngine.UI.Button CoverButton(Transform parent, string text, bool main, UnityAction onClick, bool big = false)
        {
            RectTransform rect = UiFactory.Column(parent, text, 0, 0);
            VerticalLayoutGroup inside = rect.GetComponent<VerticalLayoutGroup>();
            inside.padding = new RectOffset(28, 28, 20, 20);
            inside.childAlignment = TextAnchor.MiddleCenter;
            Image back = main ? Soft(rect.gameObject, Theme.Accent, CoverCorner) : Outlined(rect);
            rect.gameObject.AddComponent<LayoutElement>().minHeight = big ? 183f : main ? 166f : 155f;
            TextMeshProUGUI label = UiFactory.Label(rect, text, big ? TextSize.ScreenTitle : TextSize.Title, main ? Theme.AccentText : Theme.Ink, main ? FontStyles.Normal : FontStyles.Bold, main ? Face.Title : Face.Body);
            label.alignment = TextAlignmentOptions.Center;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                if (main)
                {
                    Sounds.Play(Sound.WoodKnock);
                }

                onClick();
            });
            return button;
        }

        /// <summary>Un fondo del color de la tarjeta con un borde fino, las dos cosas con las mismas esquinas.</summary>
        public static Image Outlined(RectTransform rect)
        {
            Image edge = Soft(rect.gameObject, Theme.PanelLine, CoverCorner);
            RectTransform fill = UiFactory.Child(rect, "Relleno");
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(fill);
            fill.offsetMin = new Vector2(4f, 4f);
            fill.offsetMax = new Vector2(-4f, -4f);
            Soft(fill.gameObject, Theme.Card, CoverCorner - 4f).raycastTarget = false;
            return edge;
        }

        private static void RoundedCard(RectTransform rect, Color color) =>
            UiFactory.RoundedImage(rect.gameObject, color).pixelsPerUnitMultiplier = 0.45f;

        private static void Slanted(RectTransform rect, Color color)
        {
            SlantBlock block = rect.gameObject.AddComponent<SlantBlock>();
            block.Slant = CoverSlant;
            block.color = color;
            block.raycastTarget = false;
        }

        /// <summary>Ocupa todo el ancho entre dos alturas de la pantalla, con <paramref name="more"/> puntos de más hacia abajo.</summary>
        private static void Between(RectTransform rect, float from, float to, float more)
        {
            rect.anchorMin = new Vector2(0f, from);
            rect.anchorMax = new Vector2(1f, to);
            rect.offsetMin = new Vector2(0f, -more);
            rect.offsetMax = Vector2.zero;
        }
    }
}
