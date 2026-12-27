#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// MiTubo, la app de videos del celular, en su parte gratis, dibujada igual al boceto v3 que
    /// aprobó Isaias el 11-12-2026 (https://claude.ai/artifact/WacP9yAFWyrTnQEroVPCps). El 12-12
    /// pidió rehacerla porque la primera versión "se sentía muy de niño": botones gigantes de
    /// color, miniaturas planas con emojis. Ahora es una app de videos adulta: miniaturas 16:9 con
    /// la pieza en 3D y la persona que grabó encima, filtros finos con borde, caras redondas
    /// chicas, botones de pastilla con íconos de línea y la barra de abajo (Inicio, Cortos, Crear,
    /// Siguiendo, Tú). Tres páginas: Inicio, el video abierto y Tú. Regla: aquí no se decide
    /// nada; se dibuja lo que da <see cref="LifePresenter.MiTubo"/> y se le pasan los toques.
    /// Accesible: lo elegido va en negrita y con borde o fondo (nunca solo el color), lo feo con
    /// ▲, todo lo tocable tiene el alto de un botón aunque se vea más fino, nada parpadea.
    /// </summary>
    public static partial class MiTuboScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = "app.mitubo";

        /// <summary>Tamaño (en pixeles) de la persona recortada que va encima de la miniatura.</summary>
        public const int CutoutWidth = 360;

        public const int CutoutHeight = 480;

        /// <summary>Alto de una miniatura 16:9 a lo ancho de la pantalla del celular.</summary>
        private const float WideHeight = 468f;

        /// <summary>Un corto: alto y ancho (9:16, como en el boceto).</summary>
        private const float ShortWidth = 262f;

        private const float ShortHeight = 466f;

        /// <summary>El alto que se toca de una pastilla o un filtro (lo que se ve es más fino).</summary>
        private const float TapHeight = 104f;

        /// <summary>Grosor del borde de filtros, pastillas y tarjetas.</summary>
        private const int Border = 3;

        /// <summary>Lado del ícono dentro de una pastilla.</summary>
        private const float PillIcon = 40f;

        /// <summary>Las páginas de la app.</summary>
        public enum Page
        {
            Home,
            Watch,
            Profile,

            /// <summary>El estudio para grabar un video en 5 pasos (paquete Creador de contenido).</summary>
            Studio,

            /// <summary>Tu video, después de subirlo: avisos, comentarios y estadísticas (la clave es su posición en tu canal).</summary>
            MyVideo,

            /// <summary>El directo: prepararlo, vivirlo y su resumen (paquete Creador de contenido).</summary>
            Live,
        }

        /// <summary>Lo que el celular le presta a MiTubo para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, RectTransform tools, RectTransform nav, LifePresenter presenter, Action<string, bool> prepare,
                Action<Page, string> open, Action changed, Func<HomeMemberView, Texture> photo, Func<HomeMemberView, Texture> cutout)
            {
                Body = body;
                Tools = tools;
                Nav = nav;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Changed = changed;
                Photo = photo;
                Cutout = cutout;
            }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            /// <summary>Los botones de la derecha de la barra de arriba (los avisos).</summary>
            public RectTransform Tools { get; }

            /// <summary>La barra de abajo de la app.</summary>
            public RectTransform Nav { get; }

            public LifePresenter Presenter { get; }

            /// <summary>
            /// Limpia la pantalla y pone la barra con el logo, el nombre de la página y los colores
            /// de MiTubo. Con true, Volver lleva a la portada de MiTubo; con false, al celular.
            /// </summary>
            public Action<string, bool> Prepare { get; }

            /// <summary>Abre otra página (con la clave del video, si es uno).</summary>
            public Action<Page, string> Open { get; }

            /// <summary>Avisa a la vida que algo cambió (tu plata, el globo del ícono).</summary>
            public Action Changed { get; }

            /// <summary>La foto carnet de una figura (su cara del 3D), para las caras redondas.</summary>
            public Func<HomeMemberView, Texture> Photo { get; }

            /// <summary>La misma persona sin fondo, para ponerla encima de su pieza en la miniatura.</summary>
            public Func<HomeMemberView, Texture> Cutout { get; }
        }

        /// <summary>El filtro elegido en Inicio (se recuerda entre páginas).</summary>
        public static string Filter { get; set; } = LifePresenter.MiTuboAll;

        /// <summary>Qué panel está abierto bajo el video: compartir o apoyar (o ninguno).</summary>
        private static string _panel = string.Empty;

        /// <summary>Lo que pasó con tu último toque (se muestra una vez): "No te alcanza", "Se lo mandaste a…".</summary>
        private static string _answer = string.Empty;

        /// <summary>Si en Tú se muestra la tarjeta de tu canal con candado (al tocar Crear).</summary>
        private static bool _lockOpen;

        /// <summary>Hasta dónde bajar al abrir la página (Cortos, en la barra de abajo, baja a los cortos).</summary>
        private static string _scrollGoal = string.Empty;

        /// <summary>Para las capturas: hasta dónde bajar la pantalla ("cortos", "comentarios" o "compartir"; vacío, arriba).</summary>
        public static string ScrollForCapture { get; set; } = string.Empty;

        /// <summary>La parte que se quiere ver arriba (los cortos, los comentarios o el panel de compartir).</summary>
        private static RectTransform? _scrollTarget;

        private static string _scrollWanted = string.Empty;

        /// <summary>Para las capturas: deja abierto un panel bajo el video ("compartir" o "apoyar").</summary>
        public static void OpenPanelForCapture(string panel) => _panel = panel;

        /// <summary>Dibuja una página de MiTubo.</summary>
        public static void Draw(Frame frame, Page page, string videoKey)
        {
            LifePresenter presenter = frame.Presenter;
            string title = page == Page.Watch ? presenter.Text("ui.mitubo.video") : page == Page.Profile ? presenter.Text("ui.mitubo.tu")
                : page == Page.Studio ? presenter.Text("ui.mitubo.estudio")
                : page == Page.Live ? LiveTitle(presenter)
                : page == Page.MyVideo ? presenter.Text("ui.mitubo.tv.titulo") : string.Empty;
            CloseCard();
            StopLive();
            frame.Prepare(title, page == Page.Watch || page == Page.MyVideo || page == Page.Live);
            MiTuboView? view = presenter.MiTubo(Filter);
            if (view == null)
            {
                return;
            }

            _scrollTarget = null;
            _scrollWanted = ScrollForCapture.Length > 0 ? ScrollForCapture : _scrollGoal;
            _scrollGoal = string.Empty;
            switch (page)
            {
                case Page.Watch:
                    DrawWatch(frame, videoKey);
                    break;
                case Page.Studio:
                    DrawStudio(frame);
                    break;
                case Page.MyVideo:
                    DrawMyVideo(frame, videoKey);
                    break;
                case Page.Live:
                    DrawLive(frame);
                    break;
                case Page.Profile:
                    DrawProfile(frame, view);
                    Nav(frame, Page.Profile);
                    break;
                default:
                    Bell(frame, view.NewVideos);
                    DrawHome(frame, view);
                    Nav(frame, Page.Home);
                    if (view.NewVideos > 0)
                    {
                        presenter.OpenMiTubo();
                        frame.Changed();
                    }

                    break;
            }

            if (_scrollWanted.Length > 0 && _scrollTarget != null)
            {
                ScrollTo(frame.Body, _scrollTarget);
            }
        }

        /// <summary>Baja la lista hasta que esa parte quede arriba.</summary>
        private static void ScrollTo(RectTransform body, RectTransform target)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            ScrollRect? scroll = body.GetComponentInParent<ScrollRect>();
            if (scroll == null)
            {
                return;
            }

            RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            float hidden = body.rect.height - viewport.rect.height;
            if (hidden <= 0f)
            {
                return;
            }

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float top = body.rect.yMax - body.InverseTransformPoint(corners[1]).y;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - ((top - 40f) / hidden));
        }

        // ─── Barra de arriba y barra de abajo ───

        /// <summary>
        /// La campana de arriba a la derecha, con cuántos videos nuevos subió tu gente. Al tocarla
        /// se ven solo los videos de tu gente.
        /// </summary>
        private static void Bell(Frame frame, int count)
        {
            frame.Tools.gameObject.SetActive(true);
            Button bell = TapArea(frame.Tools, "Avisos", () =>
            {
                Filter = LifePresenter.MiTuboPeople;
                frame.Open(Page.Home, string.Empty);
            });
            LayoutElement size = bell.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 112f;
            HorizontalLayoutGroup layout = bell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            // Sin estirarse: si no, la barra de arriba se queda con la mitad de la pantalla.
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Image icon = Icons.Place(bell.transform, "mitubo.campana", 64f, Theme.MiTuboInk);
            if (count <= 0)
            {
                return;
            }

            // El número de avisos, arriba a la derecha de la campana, como en las apps.
            RectTransform dot = UiFactory.Child(icon.rectTransform, "Cuantos");
            dot.anchorMin = dot.anchorMax = new Vector2(1f, 1f);
            dot.pivot = new Vector2(0.5f, 0.5f);
            dot.anchoredPosition = new Vector2(-6f, -8f);
            dot.sizeDelta = new Vector2(46f, 46f);
            Image disc = dot.gameObject.AddComponent<Image>();
            disc.sprite = Icons.Get(Icons.Disc);
            disc.color = Theme.MiTuboAccent;
            disc.raycastTarget = false;
            TextMeshProUGUI number = UiFactory.Label(dot, count > 9 ? "9+" : count.ToString(), TextSize.Note, Theme.MiTuboAccentInk, FontStyles.Bold, Face.Mono);
            UiFactory.Stretch(number.rectTransform);
            number.alignment = TextAlignmentOptions.Center;
            number.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// La barra de abajo, como en las apps de videos: Inicio, Cortos, Crear, Siguiendo y Tú.
        /// La página abierta va con su raya de color arriba, en negrita y con la letra clara.
        /// </summary>
        private static void Nav(Frame frame, Page page)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform nav = frame.Nav;
            nav.gameObject.SetActive(true);
            RectTransform line = UiFactory.Child(nav, "Raya");
            line.gameObject.AddComponent<Image>().color = Theme.MiTuboSoft;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = Border;

            RectTransform row = Row(nav, "Botones", 0);
            row.gameObject.AddComponent<Image>().color = Theme.MiTuboTop;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(6, 6, 0, 8);
            string current = page == Page.Studio ? "crear" : page == Page.Profile ? "tu" : Filter == LifePresenter.MiTuboPeople ? "siguiendo" : "inicio";
            NavItem(frame, row, "mitubo.inicio", presenter.Text("ui.mitubo.inicio"), current == "inicio", () =>
            {
                Filter = LifePresenter.MiTuboAll;
                frame.Open(Page.Home, string.Empty);
            });
            NavItem(frame, row, "mitubo.cortos", presenter.Text("ui.mitubo.nav.cortos"), false, () =>
            {
                Filter = LifePresenter.MiTuboAll;
                _scrollGoal = "cortos";
                frame.Open(Page.Home, string.Empty);
            });
            NavItem(frame, row, "mitubo.crear", presenter.Text("ui.mitubo.nav.crear"), page == Page.Studio, () =>
            {
                if (presenter.MiTuboChannel()?.HasChannel == true)
                {
                    StartStudio();
                    frame.Open(Page.Studio, string.Empty);
                    return;
                }

                _lockOpen = true;
                frame.Open(Page.Profile, string.Empty);
            });
            NavItem(frame, row, "mitubo.suscripciones", presenter.Text("ui.mitubo.nav.siguiendo"), current == "siguiendo", () =>
            {
                Filter = LifePresenter.MiTuboPeople;
                frame.Open(Page.Home, string.Empty);
            });
            NavItem(frame, row, "mitubo.tu", presenter.Text("ui.mitubo.tu"), current == "tu", () => frame.Open(Page.Profile, string.Empty));
        }

        private static void NavItem(Frame frame, RectTransform row, string icon, string text, bool on, UnityAction onClick)
        {
            Button item = TapArea(row, text, onClick);
            LayoutElement itemSize = item.GetComponent<LayoutElement>();
            itemSize.minHeight = 128f;
            itemSize.minWidth = 0f;
            itemSize.preferredWidth = 1f;
            itemSize.flexibleWidth = 1f;
            VerticalLayoutGroup column = item.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.UpperCenter;
            column.spacing = 4;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;

            // La raya de color arriba de la página abierta (también va en negrita: nunca solo el color).
            RectTransform mark = UiFactory.Child(item.transform, "Raya");
            LayoutElement markSize = mark.gameObject.AddComponent<LayoutElement>();
            markSize.minWidth = markSize.preferredWidth = 72f;
            markSize.minHeight = markSize.preferredHeight = 6f;
            Image markImage = mark.gameObject.AddComponent<Image>();
            markImage.color = on ? Theme.MiTuboAccent : Color.clear;
            markImage.raycastTarget = false;

            Color ink = on ? Theme.MiTuboInk : Theme.MiTuboMuted;
            Icons.Place(item.transform, icon, 58f, ink);
            TextMeshProUGUI label = UiFactory.Label(item.transform, text, TextSize.Note, ink, on ? FontStyles.Bold : FontStyles.Normal);
            label.alignment = TextAlignmentOptions.Top;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        // ─── Inicio ───

        /// <summary>
        /// Inicio, como el boceto: la fila de filtros finos, el primer video grande, los cortos y
        /// después el resto de los videos (los de tu gente primero, con su marca TU GENTE).
        /// </summary>
        private static void DrawHome(Frame frame, MiTuboView view)
        {
            LifePresenter presenter = frame.Presenter;
            Chips(frame, view.Chips);
            if (view.Videos.Count == 0)
            {
                Muted(frame.Body, presenter.Text(Filter == LifePresenter.MiTuboPeople ? "ui.mitubo.gente_sin_videos" : "ui.mitubo.sin_videos"));
            }

            for (int i = 0; i < view.Videos.Count; i++)
            {
                if (i == 1 && view.Shorts.Count > 0)
                {
                    Shorts(frame, view.Shorts);
                }

                VideoCard(frame, view.Videos[i]);
            }

            if (view.Videos.Count < 2 && view.Shorts.Count > 0)
            {
                Shorts(frame, view.Shorts);
            }
        }

        /// <summary>Los filtros en una fila que se desliza: finos, con borde; el elegido con borde de color y en negrita.</summary>
        private static void Chips(Frame frame, IReadOnlyList<MiTuboChipView> chips)
        {
            RectTransform row = Pieces.SideRow(frame.Body, TapHeight, 14);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (MiTuboChipView chip in chips)
            {
                bool chosen = chip.Id == Filter;
                string id = chip.Id;
                Outlined(row, chip.Name, null, chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk,
                    chosen ? Border + 2 : Border, 22f, 24, chosen, () =>
                    {
                        Filter = id;
                        frame.Open(Page.Home, string.Empty);
                    });
            }
        }

        /// <summary>
        /// Un video en la portada, como el boceto: la miniatura 16:9 (su pieza en 3D con quien lo
        /// grabó, TU GENTE si es de tu gente, NUEVO si no lo habías visto y su largo en la esquina)
        /// y abajo la cara redonda del canal, el título y una sola línea con el canal, las vistas y
        /// hace cuánto. Se toca entero para verlo.
        /// </summary>
        private static void VideoCard(Frame frame, MiTuboCardView video)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = UiFactory.Column(frame.Body, "Video", 0, 16);
            Button button = card.gameObject.AddComponent<Button>();
            Image hit = card.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            button.targetGraphic = hit;
            string key = video.Key;
            button.onClick.AddListener(() => Watch(frame, key));

            RectTransform thumb = Thumbnail(frame, card, video, WideHeight, null);
            Tags(presenter, thumb, video);
            Corner(thumb, video.Length, new Vector2(1f, 0f), new Vector2(-14f, 14f));

            RectTransform below = Row(card, "Debajo", 22);
            HorizontalLayoutGroup layout = below.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            Avatar(frame, below, video.Figure, video.Channel, 96f);
            RectTransform text = UiFactory.Column(below, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, video.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(text, video.Channel + " · " + video.Views + " · " + video.When, TextSize.Note, Theme.MiTuboMuted);
            Space(frame.Body, 14f);
            if (video.IsNew)
            {
                Moves.FadeIn(card.gameObject);
            }
        }

        /// <summary>Las marcas de arriba a la izquierda de la miniatura: TU GENTE y NUEVO.</summary>
        private static void Tags(LifePresenter presenter, RectTransform thumb, MiTuboCardView video)
        {
            float x = 14f;
            if (video.Relation.Length > 0)
            {
                RectTransform tag = Corner(thumb, presenter.Text("ui.mitubo.tu_gente"), new Vector2(0f, 1f), new Vector2(x, -14f), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
                LayoutRebuilder.ForceRebuildLayoutImmediate(tag);
                x += tag.rect.width + 10f;
            }

            if (video.IsNew)
            {
                Corner(thumb, presenter.Text("ui.mitubo.nuevo"), new Vector2(0f, 1f), new Vector2(x, -14f));
            }
        }

        /// <summary>
        /// Los cortos: una fila que se desliza de miniaturas altas (9:16) con su pieza, la persona
        /// y abajo, sobre una sombra, el título y las vistas.
        /// </summary>
        private static void Shorts(Frame frame, IReadOnlyList<MiTuboCardView> shorts)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform head = Row(frame.Body, "Cortos", 12);
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.childForceExpandWidth = false;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            Icons.Place(head, "mitubo.cortos", 44f, Theme.MiTuboAccent);
            Kicker(head, presenter.Text("ui.mitubo.cortos"));
            if (_scrollWanted == "cortos")
            {
                _scrollTarget = head;
            }

            RectTransform row = Pieces.SideRow(frame.Body, ShortHeight, 16);
            foreach (MiTuboCardView video in shorts)
            {
                RectTransform thumb = Thumbnail(frame, row, video, ShortHeight, ShortWidth);
                Button button = thumb.gameObject.AddComponent<Button>();
                button.targetGraphic = thumb.GetComponent<Image>();
                string key = video.Key;
                button.onClick.AddListener(() => Watch(frame, key));

                RectTransform shade = UiFactory.Column(thumb, "Sombra", 14, 2, Theme.MiTuboShade);
                shade.GetComponent<Image>().pixelsPerUnitMultiplier = 100f;
                shade.anchorMin = new Vector2(0f, 0f);
                shade.anchorMax = new Vector2(1f, 0f);
                shade.pivot = new Vector2(0.5f, 0f);
                shade.offsetMin = shade.offsetMax = Vector2.zero;
                shade.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                shade.GetComponent<Image>().raycastTarget = false;
                TextMeshProUGUI title = UiFactory.Label(shade, video.Title, TextSize.Note, Theme.MiTuboShadeInk, FontStyles.Bold);
                title.maxVisibleLines = 2;
                title.overflowMode = TextOverflowModes.Ellipsis;
                TextMeshProUGUI views = UiFactory.Label(shade, video.Views, TextSize.Note, Theme.MiTuboShadeInk);
                views.textWrappingMode = TextWrappingModes.NoWrap;
                views.overflowMode = TextOverflowModes.Ellipsis;
            }

            Space(frame.Body, 14f);
        }

        /// <summary>
        /// La miniatura: la pieza en 3D del tema del video (hecha en Blender) y encima la persona
        /// que lo grabó, con su misma cara y cuerpo, de la cintura para arriba como en un video de
        /// verdad. Con <paramref name="width"/> es un corto (se ve el centro de la pieza); sin él,
        /// ocupa todo el ancho en 16:9.
        /// </summary>
        private static RectTransform Thumbnail(Frame frame, RectTransform parent, MiTuboCardView video, float height, float? width)
        {
            RectTransform thumb = UiFactory.Child(parent, "Miniatura");
            LayoutElement size = thumb.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            if (width.HasValue)
            {
                size.minWidth = size.preferredWidth = width.Value;
                size.flexibleWidth = 0;
            }

            Image back = UiFactory.RoundedImage(thumb.gameObject, Theme.MiTuboThumb(video.CategoryId));
            back.pixelsPerUnitMultiplier = 28f / 26f;
            back.raycastTarget = true;
            thumb.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            int dot = video.CategoryId.LastIndexOf('.');
            Texture2D? room = Resources.Load<Texture2D>("MiTubo/fondo." + video.CategoryId.Substring(dot + 1));
            if (room != null)
            {
                RectTransform place = UiFactory.Child(thumb, "Pieza");
                UiFactory.Stretch(place);
                RawImage picture = place.gameObject.AddComponent<RawImage>();
                picture.texture = room;
                picture.raycastTarget = false;
                if (width.HasValue)
                {
                    // El corto es alto: se ve la franja del centro de la pieza, sin estirarla.
                    float part = (width.Value / height) / ((float)room.width / room.height);
                    picture.uvRect = new Rect((1f - part) / 2f, 0f, part, 1f);
                }
            }

            if (video.Figure != null)
            {
                RectTransform person = UiFactory.Child(thumb, "Persona");
                person.anchorMin = person.anchorMax = new Vector2(0.5f, 0f);
                person.pivot = new Vector2(0.5f, 0f);
                float tall = width.HasValue ? width.Value * 4f / 3f : height * 1.04f;
                person.sizeDelta = new Vector2(tall * CutoutWidth / CutoutHeight, tall);
                // En un corto la persona va más arriba: abajo va la sombra con el título.
                person.anchoredPosition = new Vector2(0f, width.HasValue ? height * 0.12f : 0f);
                RawImage cutout = person.gameObject.AddComponent<RawImage>();
                cutout.texture = frame.Cutout(video.Figure);
                cutout.raycastTarget = false;
            }

            return thumb;
        }

        /// <summary>Una cajita de letra de máquina en una esquina de la miniatura (el largo, TU GENTE, NUEVO).</summary>
        private static RectTransform Corner(RectTransform thumb, string text, Vector2 corner, Vector2 offset, Color? back = null, Color? ink = null)
        {
            RectTransform tag = UiFactory.Child(thumb, "Marca");
            tag.anchorMin = tag.anchorMax = tag.pivot = corner;
            tag.anchoredPosition = offset;
            Color badge = Theme.MiTuboBadge;
            Image image = UiFactory.RoundedImage(tag.gameObject, back ?? new Color(badge.r, badge.g, badge.b, 0.82f));
            image.pixelsPerUnitMultiplier = 28f / 10f;
            image.raycastTarget = false;
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fit = tag.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI label = UiFactory.Label(tag, text, TextSize.Note, ink ?? Theme.MiTuboBadgeInk, FontStyles.Bold, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return tag;
        }

        private static void Watch(Frame frame, string key)
        {
            frame.Presenter.WatchMiTubo(key);
            _panel = string.Empty;
            _answer = string.Empty;
            frame.Open(Page.Watch, key);
        }

        // ─── El video abierto ───

        /// <summary>
        /// El video abierto, como el boceto: la miniatura grande, el título y sus vistas, el canal
        /// con su cara y Suscribirme a la derecha, las pastillas (me gusta, compartir, apoyar), lo
        /// que pasó con tu último toque y los comentarios.
        /// </summary>
        private static void DrawWatch(Frame frame, string key)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboWatchView? watch = presenter.MiTuboWatch(key);
            if (watch == null)
            {
                frame.Open(Page.Home, string.Empty);
                return;
            }

            MiTuboCardView video = watch.Video;
            RectTransform thumb = Thumbnail(frame, frame.Body, video, WideHeight, null);
            Corner(thumb, video.Length, new Vector2(1f, 0f), new Vector2(-14f, 14f));

            RectTransform about = UiFactory.Column(frame.Body, "Título", 0, 4);
            UiFactory.Label(about, video.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(about, video.Views + " · " + video.When, TextSize.Note, Theme.MiTuboMuted);

            RectTransform channel = Row(frame.Body, "Canal", 20);
            HorizontalLayoutGroup channelLayout = channel.GetComponent<HorizontalLayoutGroup>();
            channelLayout.childForceExpandWidth = false;
            channelLayout.childAlignment = TextAnchor.MiddleLeft;
            Avatar(frame, channel, video.Figure, video.Channel, 92f);
            RectTransform who = UiFactory.Column(channel, "Quién", 0, 2);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(who, video.Channel, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(who, video.Relation.Length > 0 ? watch.Subscribers + " · " + video.Relation : watch.Subscribers, TextSize.Note, Theme.MiTuboMuted);
            if (watch.CanInteract)
            {
                string channelKey = video.ChannelKey;
                bool subscribed = watch.Subscribed;
                Outlined(channel, presenter.Text(subscribed ? "ui.mitubo.suscrito" : "ui.mitubo.suscribirse"), null,
                    subscribed ? Theme.MiTuboSoft : Theme.MiTuboInk, subscribed ? Theme.MiTuboSoft : Theme.MiTuboInk,
                    subscribed ? Theme.MiTuboInk : Theme.MiTuboBack, Border, 40f, 30, true, () =>
                    {
                        presenter.SubscribeMiTubo(channelKey);
                        frame.Open(Page.Watch, key);
                    });
            }

            Actions(frame, watch, key);
            if (watch.LockReason.Length > 0)
            {
                RectTransform locked = Row(frame.Body, "Sin cuenta", 14);
                HorizontalLayoutGroup lockedLayout = locked.GetComponent<HorizontalLayoutGroup>();
                lockedLayout.childForceExpandWidth = false;
                lockedLayout.childAlignment = TextAnchor.UpperLeft;
                Icons.Place(locked, "mitubo.candado", 40f, Theme.MiTuboMuted);
                Muted(locked, watch.LockReason).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (_answer.Length > 0)
            {
                RectTransform answer = Card(frame.Body, "Lo que pasó", Theme.MiTuboMine, Theme.MiTuboMine, 22);
                UiFactory.Label(answer, _answer, TextSize.Body, Theme.MiTuboMineInk, FontStyles.Bold);
                Moves.FadeIn(answer.gameObject);
                _answer = string.Empty;
            }

            if (_panel == "compartir" && watch.ShareTo.Count > 0)
            {
                SharePanel(frame, watch, key);
            }
            else if (_panel == "apoyar" && watch.SupportAmounts.Count > 0)
            {
                SupportPanel(frame, watch, key);
            }

            Comments(frame, watch, key);
        }

        /// <summary>Las pastillas bajo el video: me gusta con su número, Compartir y Apoyar (si se puede).</summary>
        private static void Actions(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform row = Row(frame.Body, "Botones", 14);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Button like = Pill(row, watch.Liked ? "mitubo.megusta.dado" : "mitubo.megusta", watch.Likes.ToString(), watch.Liked, () =>
            {
                presenter.LikeMiTubo(key);
                frame.Open(Page.Watch, key);
            });
            like.interactable = watch.CanInteract;

            if (watch.Shared)
            {
                Pill(row, "mitubo.listo", presenter.Text("ui.mitubo.compartido"), false, () => { }).interactable = false;
            }
            else if (watch.ShareTo.Count > 0)
            {
                PanelPill(frame, row, "mitubo.compartir", presenter.Text("ui.mitubo.compartir"), "compartir", key);
            }

            if (watch.Supported.Length > 0)
            {
                Pill(row, "mitubo.listo", presenter.Text("ui.mitubo.apoyaste", watch.Supported), false, () => { }).interactable = false;
            }
            else if (watch.SupportAmounts.Count > 0)
            {
                PanelPill(frame, row, "mitubo.apoyar", presenter.Text("ui.mitubo.apoyar"), "apoyar", key);
            }
        }

        private static void PanelPill(Frame frame, RectTransform row, string icon, string text, string panel, string key)
        {
            bool open = _panel == panel;
            Pill(row, icon, text, open, () =>
            {
                _panel = open ? string.Empty : panel;
                frame.Open(Page.Watch, key);
            });
        }

        /// <summary>Compartir: una hoja con tu gente en pastillas con su cara; al tocar a alguien le llega por Mensajito.</summary>
        private static void SharePanel(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform panel = Card(frame.Body, "Compartir", Theme.MiTuboSoft, Theme.MiTuboCard, 24);
            if (_scrollWanted == "compartir")
            {
                _scrollTarget = panel;
            }

            Kicker(panel, presenter.Text("ui.mitubo.mandar_a"));
            RectTransform row = Pieces.SideRow(panel, TapHeight, 12);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (MiTuboContactView contact in watch.ShareTo)
            {
                int id = contact.Id;
                string name = contact.Name;
                Outlined(row, name, contact.Figure != null ? frame.Photo(contact.Figure) : null, Theme.MiTuboSoft, Theme.MiTuboBack, Theme.MiTuboInk,
                    Border, 40f, 18, true, () =>
                    {
                        presenter.ShareMiTubo(key, id);
                        _panel = string.Empty;
                        _answer = "✓ " + presenter.Text("ui.mitubo.se_lo_mandaste", name);
                        frame.Changed();
                        frame.Open(Page.Watch, key);
                    });
            }

            Moves.FadeIn(panel.gameObject);
        }

        /// <summary>Apoyar: los montos de hoy en tu país en pastillas; abajo, cuánto le llega (el 70 %).</summary>
        private static void SupportPanel(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform panel = Card(frame.Body, "Apoyar", Theme.MiTuboSoft, Theme.MiTuboCard, 24);
            Kicker(panel, presenter.Text("ui.mitubo.apoyar_a", watch.Video.Channel));
            RectTransform row = Row(panel, "Montos", 14);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < watch.SupportAmounts.Count; i++)
            {
                int index = i;
                Pill(row, null, watch.SupportAmounts[i], false, () =>
                {
                    bool done = presenter.SupportMiTubo(key, index);
                    _panel = string.Empty;
                    _answer = done ? "✓ " + presenter.Text("ui.mitubo.apoyo_listo") : "× " + presenter.Text("ui.mitubo.no_alcanza");
                    frame.Changed();
                    frame.Open(Page.Watch, key);
                });
            }

            Muted(panel, presenter.Text("ui.mitubo.apoyo_nota"));
            Moves.FadeIn(panel.gameObject);
        }

        /// <summary>
        /// Los comentarios: "Comentarios" con cuántos hay, las tres formas de comentar en pastillas
        /// (si puedes) y la lista: el tuyo en amarillo con lo que te contestó, los demás con su cara
        /// redonda (los feos con ▲) y cuántos más hay.
        /// </summary>
        private static void Comments(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            Space(frame.Body, 6f);
            RectTransform header = Row(frame.Body, "Comentarios", 14);
            HorizontalLayoutGroup headerLayout = header.GetComponent<HorizontalLayoutGroup>();
            headerLayout.childForceExpandWidth = false;
            headerLayout.childAlignment = TextAnchor.LowerLeft;
            UiFactory.Label(header, presenter.Text("ui.mitubo.comentarios"), TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(header, watch.CommentCount.ToString(), TextSize.Body, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            UiFactory.Child(header, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(header, presenter.Text("ui.mitubo.relevantes"), TextSize.Note, Theme.MiTuboMuted);
            Icons.Place(header, "mitubo.abajo", 36f, Theme.MiTuboMuted);
            if (_scrollWanted == "comentarios")
            {
                _scrollTarget = header;
            }

            if (watch.CanComment && watch.ToneNames.Count == watch.Tones.Count)
            {
                Kicker(frame.Body, presenter.Text("ui.mitubo.tu_comentas"));
                RectTransform tones = Row(frame.Body, "Comentar", 14);
                HorizontalLayoutGroup layout = tones.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                for (int i = 0; i < watch.ToneNames.Count; i++)
                {
                    int index = i;
                    Pill(tones, null, watch.ToneNames[i], false, () =>
                    {
                        presenter.CommentMiTubo(key, index);
                        frame.Changed();
                        frame.Open(Page.Watch, key);
                    });
                }
            }

            if (watch.Comments.Count == 0)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.sin_comentarios"));
            }

            foreach (MiTuboCommentView comment in watch.Comments)
            {
                Comment(frame, watch, comment);
            }

            if (watch.MoreComments > 0)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.mas_comentarios", watch.MoreComments)).alignment = TextAlignmentOptions.Top;
            }
        }

        private static void Comment(Frame frame, MiTuboWatchView watch, MiTuboCommentView comment)
        {
            RectTransform card = Row(frame.Body, "Comentario", 18);
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            if (comment.IsYours)
            {
                // El tuyo, en el amarillo de lo tuyo (como en todo el juego).
                Image mine = UiFactory.RoundedImage(card.gameObject, Theme.MiTuboMine);
                mine.pixelsPerUnitMultiplier = 28f / 26f;
                mine.raycastTarget = false;
                layout.padding = new RectOffset(16, 16, 16, 16);
            }

            Avatar(frame, card, comment.Figure, comment.Author.TrimStart('@'), 78f);
            RectTransform text = UiFactory.Column(card, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform who = Row(text, "Quién", 0);
            HorizontalLayoutGroup whoLayout = who.GetComponent<HorizontalLayoutGroup>();
            whoLayout.childForceExpandWidth = false;
            whoLayout.childAlignment = TextAnchor.LowerLeft;
            string author = comment.Relation.Length > 0 && comment.Relation != comment.Author ? comment.Author + " (" + comment.Relation + ")" : comment.Author;
            UiFactory.Label(who, author, TextSize.Note, comment.IsYours ? Theme.MiTuboMineInk : Theme.MiTuboInk, FontStyles.Bold);
            if (comment.When.Length > 0)
            {
                UiFactory.Label(who, " · " + comment.When, TextSize.Note, Theme.MiTuboMuted);
            }

            UiFactory.Label(text, (comment.IsRude ? "▲ " : string.Empty) + comment.Text, TextSize.Body, comment.IsRude ? Theme.MiTuboBadInk : Theme.MiTuboInk);
            if (comment.Likes > 0)
            {
                RectTransform likes = Row(text, "Me gusta", 8);
                HorizontalLayoutGroup likesLayout = likes.GetComponent<HorizontalLayoutGroup>();
                likesLayout.childForceExpandWidth = false;
                likesLayout.childAlignment = TextAnchor.MiddleLeft;
                Icons.Place(likes, "mitubo.megusta", 34f, Theme.MiTuboMuted);
                UiFactory.Label(likes, comment.Likes.ToString(), TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            }

            if (comment.Reply.Length > 0)
            {
                // Lo que te contestó, con su raya de color a la izquierda, como una respuesta.
                RectTransform reply = Row(text, "Respuesta", 14);
                HorizontalLayoutGroup replyLayout = reply.GetComponent<HorizontalLayoutGroup>();
                replyLayout.childForceExpandWidth = false;
                replyLayout.childForceExpandHeight = true;
                replyLayout.padding = new RectOffset(0, 0, 8, 0);
                RectTransform bar = UiFactory.Child(reply, "Raya");
                bar.gameObject.AddComponent<Image>().color = Theme.MiTuboAccent;
                LayoutElement barSize = bar.gameObject.AddComponent<LayoutElement>();
                barSize.minWidth = barSize.preferredWidth = 5f;
                RectTransform words = UiFactory.Column(reply, "Palabras", 0, 2);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, watch.Video.Channel, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
                UiFactory.Label(words, comment.Reply, TextSize.Body, Theme.MiTuboInk);
                Moves.FadeIn(reply.gameObject);
            }
        }

        // ─── Tú ───

        /// <summary>
        /// Tú, como el boceto: tu cara y tu nombre ("Sin canal todavía"), dos cuadros (las horas del
        /// mes y a cuántos sigues), lo que más ves con sus barras y la tarjeta de tu canal con
        /// candado (viene con el paquete Creador de contenido: sale una vez, o al tocar Crear).
        /// </summary>
        private static void DrawProfile(Frame frame, MiTuboView view)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboChannelView? channel = presenter.MiTuboChannel();
            if (channel != null && channel.HasPack)
            {
                // Con el paquete: arriba tu canal (o abrirlo); abajo lo que ves, como antes.
                DrawChannel(frame, channel);
            }

            if (channel == null || !channel.HasChannel)
            {
                RectTransform me = Row(frame.Body, "Tú", 26);
                HorizontalLayoutGroup meLayout = me.GetComponent<HorizontalLayoutGroup>();
                meLayout.childForceExpandWidth = false;
                meLayout.childAlignment = TextAnchor.MiddleLeft;
                Avatar(frame, me, view.Me, view.MyName, 140f);
                RectTransform name = UiFactory.Column(me, "Nombre", 0, 2);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(name, view.MyName, TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Bold);
                Muted(name, presenter.Text("ui.mitubo.sin_canal"));
            }
            else
            {
                Kicker(frame.Body, presenter.Text("ui.mitubo.viste"));
            }

            RectTransform tiles = Row(frame.Body, "Cuadros", 18);
            Tile(tiles, presenter.Text("ui.mitubo.este_mes"), view.MonthHours, presenter.Text("ui.mitubo.viendo_videos"));
            Tile(tiles, presenter.Text("ui.mitubo.sigues_a"), view.Following.ToString(),
                view.FollowingPeople == 1 ? presenter.Text("ui.mitubo.de_tu_gente.uno") : presenter.Text("ui.mitubo.de_tu_gente", view.FollowingPeople));

            RectTransform most = Card(frame.Body, "Lo que más ves", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(most, presenter.Text("ui.mitubo.lo_que_mas_ves"));
            if (view.MostWatched.Count == 0)
            {
                Muted(most, presenter.Text("ui.mitubo.nada_visto"));
            }

            foreach (MiTuboChipView chip in view.MostWatched)
            {
                Bar(most, chip.Name, chip.Percent);
            }

            if (view.MostWatched.Count > 0)
            {
                Muted(most, presenter.Text("ui.mitubo.lo_que_mas_ves_nota"));
            }

            if (!view.HasAccount || (channel != null && channel.HasPack) || (!view.ShowLock && !_lockOpen))
            {
                _lockOpen = false;
                return;
            }

            // La tarjeta de tu canal con candado: con el logo, centrada y con borde de lo que no se
            // tiene todavía. Sale una sola vez sola; después, solo si tocas Crear.
            RectTransform lockCard = Card(frame.Body, "Tu canal", Theme.MiTuboMuted, Theme.MiTuboBack, 30);
            lockCard.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            lockCard.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            lockCard.GetComponent<VerticalLayoutGroup>().spacing = 10;
            Pieces.AppLogo(lockCard, "mitubo", 104f);
            RectTransform title = Row(lockCard, "Crear tu canal", 12);
            HorizontalLayoutGroup titleLayout = title.GetComponent<HorizontalLayoutGroup>();
            titleLayout.childForceExpandWidth = false;
            titleLayout.childAlignment = TextAnchor.MiddleCenter;
            Icons.Place(title, "mitubo.candado", 48f, Theme.MiTuboInk);
            UiFactory.Label(title, presenter.Text("ui.mitubo.crear_canal"), TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Normal, Face.Title);
            Muted(lockCard, presenter.Text("ui.mitubo.canal_paquete_nota")).alignment = TextAlignmentOptions.Top;
            Moves.FadeIn(lockCard.gameObject);
            if (view.ShowLock)
            {
                presenter.SeeMiTuboLock();
            }

            _lockOpen = false;
        }

        /// <summary>Un cuadro de Tú: rótulo chico, número grande en letra de máquina y una línea gris.</summary>
        private static void Tile(RectTransform row, string kicker, string big, string line)
        {
            RectTransform tile = Card(row, "Cuadro", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(tile, kicker);
            UiFactory.Label(tile, big, TextSize.Amount, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            Muted(tile, line);
        }

        /// <summary>Una fila de "lo que más ves": el tema, su barra de color y el porcentaje escrito.</summary>
        private static void Bar(RectTransform parent, string name, int percent)
        {
            RectTransform row = Row(parent, "Tema", 16);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI label = UiFactory.Label(row, name, TextSize.Note, Theme.MiTuboInk);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = 230f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform track = UiFactory.Child(row, "Barra");
            Image back = UiFactory.RoundedImage(track.gameObject, Theme.MiTuboSoft);
            back.pixelsPerUnitMultiplier = 28f / 11f;
            back.raycastTarget = false;
            LayoutElement trackSize = track.gameObject.AddComponent<LayoutElement>();
            trackSize.minHeight = trackSize.preferredHeight = 22f;
            trackSize.flexibleWidth = 1;
            RectTransform fill = UiFactory.Child(track, "Relleno");
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(percent / 100f), 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Image fillImage = UiFactory.RoundedImage(fill.gameObject, Theme.MiTuboAccent);
            fillImage.pixelsPerUnitMultiplier = 28f / 11f;
            fillImage.raycastTarget = false;

            TextMeshProUGUI value = UiFactory.Label(row, percent + " %", TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            LayoutElement valueSize = value.gameObject.AddComponent<LayoutElement>();
            valueSize.minWidth = valueSize.preferredWidth = 110f;
            value.alignment = TextAlignmentOptions.Right;
        }

        // ─── Piezas de MiTubo ───

        /// <summary>
        /// La cara redonda de alguien (su foto carnet del 3D en un círculo). Si no hay foto, la
        /// inicial de su nombre en un círculo, como las apps cuando alguien no tiene foto.
        /// </summary>
        private static void Avatar(Frame frame, RectTransform parent, HomeMemberView? figure, string name, float size)
        {
            RectTransform ring = UiFactory.Child(parent, "Cara");
            LayoutElement layout = ring.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
            layout.flexibleWidth = 0;
            Image disc = ring.gameObject.AddComponent<Image>();
            disc.sprite = Icons.Get(Icons.Disc);
            disc.color = Theme.MiTuboSoft;
            disc.raycastTarget = false;
            if (figure != null)
            {
                ring.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                RectTransform photo = UiFactory.Child(ring, "Foto");
                UiFactory.Stretch(photo);
                RawImage picture = photo.gameObject.AddComponent<RawImage>();
                picture.texture = frame.Photo(figure);
                // La foto carnet es 3 por 4: se toma el cuadrado de arriba, donde está la cara.
                picture.uvRect = new Rect(0f, 0.2f, 1f, 0.75f);
                picture.raycastTarget = false;
                return;
            }

            string letter = name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?";
            TextMeshProUGUI initial = UiFactory.Label(ring, letter, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Stretch(initial.rectTransform);
            initial.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Una pastilla redonda con borde (me gusta, compartir, apoyar, formas de comentar).</summary>
        private static Button Pill(RectTransform parent, string? icon, string text, bool on, UnityAction onClick)
        {
            Button pill = Outlined(parent, text, null, on ? Theme.MiTuboInk : Theme.MiTuboSoft, on ? Theme.MiTuboInk : Theme.MiTuboCard,
                on ? Theme.MiTuboBack : Theme.MiTuboInk, Border, 40f, 26, true, onClick, icon);
            return pill;
        }

        /// <summary>
        /// Lo que se toca con borde fino: un filtro o una pastilla. Se ve delgado, pero el lugar
        /// que se toca tiene el alto de un botón (<see cref="TapHeight"/>). Con foto, lleva la cara
        /// redonda de esa persona a la izquierda.
        /// </summary>
        private static Button Outlined(RectTransform parent, string text, Texture? face, Color line, Color fill, Color ink, int border, float radius,
            int padding, bool bold, UnityAction onClick, string? icon = null)
        {
            Button tap = TapArea(parent, text, onClick);
            LayoutElement tapSize = tap.GetComponent<LayoutElement>();
            tapSize.flexibleWidth = 0;
            VerticalLayoutGroup center = tap.gameObject.AddComponent<VerticalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = false;
            center.childForceExpandHeight = false;

            RectTransform edge = UiFactory.Child(tap.transform, "Borde");
            Image edgeImage = UiFactory.RoundedImage(edge.gameObject, line);
            edgeImage.pixelsPerUnitMultiplier = 28f / radius;
            edgeImage.raycastTarget = false;
            HorizontalLayoutGroup edgeLayout = edge.gameObject.AddComponent<HorizontalLayoutGroup>();
            edgeLayout.padding = new RectOffset(border, border, border, border);
            edgeLayout.childControlWidth = true;
            edgeLayout.childControlHeight = true;
            edgeLayout.childForceExpandWidth = false;
            edgeLayout.childForceExpandHeight = false;

            RectTransform inside = UiFactory.Child(edge, "Dentro");
            Image insideImage = UiFactory.RoundedImage(inside.gameObject, fill);
            insideImage.pixelsPerUnitMultiplier = 28f / Mathf.Max(1f, radius - border);
            insideImage.raycastTarget = false;
            HorizontalLayoutGroup layout = inside.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(face != null ? 10 : padding, padding, 12, 12);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if (face != null)
            {
                RectTransform ring = UiFactory.Child(inside, "Cara");
                LayoutElement ringSize = ring.gameObject.AddComponent<LayoutElement>();
                ringSize.minWidth = ringSize.preferredWidth = ringSize.minHeight = ringSize.preferredHeight = 52f;
                Image disc = ring.gameObject.AddComponent<Image>();
                disc.sprite = Icons.Get(Icons.Disc);
                disc.raycastTarget = false;
                ring.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                RectTransform photo = UiFactory.Child(ring, "Foto");
                UiFactory.Stretch(photo);
                RawImage picture = photo.gameObject.AddComponent<RawImage>();
                picture.texture = face;
                picture.uvRect = new Rect(0f, 0.2f, 1f, 0.75f);
                picture.raycastTarget = false;
            }

            if (icon != null)
            {
                Icons.Place(inside, icon, PillIcon, ink);
            }

            TextMeshProUGUI label = UiFactory.Label(inside, text, TextSize.Note, ink, bold ? FontStyles.Bold : FontStyles.Normal);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            tap.targetGraphic = edgeImage;
            return tap;
        }

        /// <summary>El lugar que se toca: transparente, con el alto de un botón.</summary>
        private static Button TapArea(Transform parent, string name, UnityAction onClick)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            Image hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(onClick);
            rect.gameObject.AddComponent<LayoutElement>().minHeight = TapHeight;
            return button;
        }

        /// <summary>Una tarjeta con borde fino (Tú, compartir, apoyar). Devuelve donde va lo de adentro.</summary>
        private static RectTransform Card(RectTransform parent, string name, Color line, Color fill, int padding)
        {
            RectTransform edge = UiFactory.Child(parent, name);
            Image edgeImage = UiFactory.RoundedImage(edge.gameObject, line);
            edgeImage.pixelsPerUnitMultiplier = 28f / 30f;
            edgeImage.raycastTarget = false;
            VerticalLayoutGroup edgeLayout = edge.gameObject.AddComponent<VerticalLayoutGroup>();
            edgeLayout.padding = new RectOffset(Border, Border, Border, Border);
            edgeLayout.childControlWidth = true;
            edgeLayout.childControlHeight = true;
            edgeLayout.childForceExpandWidth = true;
            edgeLayout.childForceExpandHeight = true;
            RectTransform inside = UiFactory.Column(edge, "Dentro", padding, 12, fill);
            inside.GetComponent<Image>().pixelsPerUnitMultiplier = 28f / 27f;
            inside.GetComponent<Image>().raycastTarget = false;
            return inside;
        }

        private static TextMeshProUGUI Muted(Transform parent, string text)
        {
            return UiFactory.Label(parent, text, TextSize.Note, Theme.MiTuboMuted);
        }

        /// <summary>Un rótulo chico en mayúsculas, en la letra de máquina.</summary>
        private static void Kicker(Transform parent, string text)
        {
            UiFactory.Label(parent, text.ToUpperInvariant(), TextSize.Note, Theme.MiTuboMuted, FontStyles.Bold, Face.Mono).characterSpacing = 4f;
        }

        private static RectTransform Row(Transform parent, string name, float spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static void Space(RectTransform parent, float height)
        {
            UiFactory.Child(parent, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }
    }
}
