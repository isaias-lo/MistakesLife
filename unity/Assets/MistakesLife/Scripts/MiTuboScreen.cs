#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// MiTubo, la app de videos del celular, en su parte gratis (bocetos v3 aprobados por Isaias el
    /// 11-12-2026: https://claude.ai/artifact/WacP9yAFWyrTnQEroVPCps). Se siente como una app de
    /// videos de verdad: miniaturas con su largo, la cara de quien sube el video, vistas y hace
    /// cuánto, filtros por lo que te gusta, cortos, y al abrir un video: me gusta, suscribirte,
    /// compartir por Mensajito, apoyar con plata y los comentarios (el tuyo con lo que te contestó,
    /// los de tu gente con su cara, y desconocidos, a veces feos). Sigue el modo del juego: café
    /// oscuro con coral (nunca negro) o rosa claro con rojo tomate. Tres páginas: Inicio, el video
    /// abierto y Tú. Regla: aquí no se decide nada; se dibuja lo que da
    /// <see cref="LifePresenter.MiTubo"/> y se le pasan los toques. Accesible: lo elegido lleva su
    /// marca (✓, ♥, •) y lo feo su ⚠, nunca solo el color; nada parpadea.
    /// </summary>
    public static class MiTuboScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = "app.mitubo";

        /// <summary>Las páginas de la app.</summary>
        public enum Page
        {
            Home,
            Watch,
            Profile,
        }

        /// <summary>Lo que el celular le presta a MiTubo para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, LifePresenter presenter, Action<string> prepare, Action<Page, string> open, Action changed, Func<HomeMemberView, Texture> photo)
            {
                Body = body;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Changed = changed;
                Photo = photo;
            }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            public LifePresenter Presenter { get; }

            /// <summary>Limpia la pantalla y pone la barra con el logo y los colores de MiTubo.</summary>
            public Action<string> Prepare { get; }

            /// <summary>Abre otra página (con la clave del video, si es uno).</summary>
            public Action<Page, string> Open { get; }

            /// <summary>Avisa a la vida que algo cambió (tu plata, el globo del ícono).</summary>
            public Action Changed { get; }

            /// <summary>La foto carnet de una figura (su cara del 3D).</summary>
            public Func<HomeMemberView, Texture> Photo { get; }
        }

        /// <summary>El filtro elegido en Inicio (se recuerda entre páginas).</summary>
        public static string Filter { get; set; } = LifePresenter.MiTuboAll;

        /// <summary>Qué panel está abierto bajo el video: compartir o apoyar (o ninguno).</summary>
        private static string _panel = string.Empty;

        /// <summary>Lo que pasó con tu último toque (se muestra una vez): "No te alcanza", "Se lo mandaste a…".</summary>
        private static string _answer = string.Empty;

        /// <summary>Si en Tú se está mostrando el aviso de que tu canal viene con el paquete.</summary>
        private static bool _lockOpen;

        /// <summary>Para las capturas: hasta dónde bajar la pantalla ("cortos", "comentarios" o "compartir"; vacío, arriba).</summary>
        public static string ScrollForCapture { get; set; } = string.Empty;

        /// <summary>Lo que la captura quiere ver arriba (los cortos, los comentarios o el panel de compartir).</summary>
        private static RectTransform? _captureTarget;

        /// <summary>Para las capturas: deja abierto un panel bajo el video ("compartir" o "apoyar").</summary>
        public static void OpenPanelForCapture(string panel) => _panel = panel;

        /// <summary>Dibuja una página de MiTubo.</summary>
        public static void Draw(Frame frame, Page page, string videoKey)
        {
            LifePresenter presenter = frame.Presenter;
            frame.Prepare(presenter.Text(AppId));
            MiTuboView? view = presenter.MiTubo(Filter);
            if (view == null)
            {
                return;
            }

            Tabs(frame, page);
            _captureTarget = null;
            switch (page)
            {
                case Page.Watch:
                    DrawWatch(frame, videoKey);
                    break;
                case Page.Profile:
                    DrawProfile(frame, view);
                    break;
                default:
                    DrawHome(frame, view);
                    if (view.NewVideos > 0)
                    {
                        presenter.OpenMiTubo();
                        frame.Changed();
                    }

                    break;
            }

            if (ScrollForCapture.Length > 0 && _captureTarget != null)
            {
                ScrollTo(frame.Body, _captureTarget);
            }
        }

        /// <summary>Baja la lista hasta que esa parte quede arriba (solo para las capturas: en el juego, el jugador baja con el dedo).</summary>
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

        /// <summary>Inicio y Tú arriba; la abierta va en el color de MiTubo, en negrita y con un punto (nunca solo el color).</summary>
        private static void Tabs(Frame frame, Page current)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform tabs = Row(frame.Body, "Páginas", 10);
            Tab(frame, tabs, presenter.Text("ui.mitubo.inicio"), Page.Home, current != Page.Profile);
            Tab(frame, tabs, presenter.Text("ui.mitubo.tu"), Page.Profile, current == Page.Profile);
            Space(frame.Body, 4f);
        }

        private static void Tab(Frame frame, RectTransform row, string text, Page page, bool chosen)
        {
            Button tab = UiFactory.MakeButton(row, chosen ? "• " + text : text, chosen ? Theme.MiTuboAccent : Theme.MiTuboCard,
                chosen ? Theme.MiTuboAccentInk : Theme.MiTuboInk, () => frame.Open(page, string.Empty), TextSize.Note, 92, 8);
            tab.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>
        /// Inicio: los filtros (Todo, Tu gente y lo que más te interesa), el aviso de videos nuevos
        /// de tu gente, los videos (los de tu gente primero) y, entre ellos, la fila de cortos.
        /// </summary>
        private static void DrawHome(Frame frame, MiTuboView view)
        {
            LifePresenter presenter = frame.Presenter;
            Chips(frame, view.Chips);
            if (view.NewVideos > 0)
            {
                RectTransform news = UiFactory.Column(frame.Body, "Nuevos", 18, 0, Theme.MiTuboAccent);
                UiFactory.Label(news, "● " + presenter.Text("ui.mitubo.nuevos", view.NewVideos), TextSize.Body, Theme.MiTuboAccentInk, FontStyles.Bold);
                Moves.FadeIn(news.gameObject);
            }

            if (view.Videos.Count == 0)
            {
                Note(frame.Body, presenter.Text(Filter == LifePresenter.MiTuboPeople ? "ui.mitubo.gente_sin_videos" : "ui.mitubo.sin_videos"));
            }

            for (int i = 0; i < view.Videos.Count; i++)
            {
                if (i == 2 && view.Shorts.Count > 0)
                {
                    Shorts(frame, view.Shorts);
                }

                VideoCard(frame, view.Videos[i]);
            }

            if (view.Videos.Count < 3 && view.Shorts.Count > 0)
            {
                Shorts(frame, view.Shorts);
            }
        }

        /// <summary>Los filtros en dos filas de tres; el elegido en el color de MiTubo con ✓.</summary>
        private static void Chips(Frame frame, IReadOnlyList<MiTuboChipView> chips)
        {
            RectTransform? row = null;
            for (int i = 0; i < chips.Count; i++)
            {
                if (i % 3 == 0)
                {
                    row = Row(frame.Body, "Filtros", 10);
                }

                MiTuboChipView chip = chips[i];
                bool chosen = chip.Id == Filter;
                string text = (chosen ? "✓ " : string.Empty) + chip.Name;
                Button button = UiFactory.MakeButton(row!, text, chosen ? Theme.MiTuboInk : Theme.MiTuboSoft, chosen ? Theme.MiTuboBack : Theme.MiTuboInk, () =>
                {
                    Filter = chip.Id;
                    frame.Open(Page.Home, string.Empty);
                }, TextSize.Note, 80, 6);
                button.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
            }

            Space(frame.Body, 4f);
        }

        /// <summary>
        /// Un video en la portada: la miniatura (con la cara de quien lo subió si es de tu gente, el
        /// ícono de su tema, "NUEVO" si no lo habías visto y su largo en la esquina) y abajo su
        /// título, el canal y sus vistas. Se toca entero para verlo.
        /// </summary>
        private static void VideoCard(Frame frame, MiTuboCardView video)
        {
            RectTransform card = UiFactory.Column(frame.Body, "Video", 0, 10);
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = UiFactory.RoundedImage(card.gameObject, Theme.MiTuboBack);
            string key = video.Key;
            button.onClick.AddListener(() => Watch(frame, key));
            Thumbnail(frame, card, video, 330f);

            RectTransform below = Row(card, "Debajo", 16);
            HorizontalLayoutGroup layout = below.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            Avatar(frame, below, video.Figure, video.CategoryIcon, 96f);
            RectTransform text = UiFactory.Column(below, "Texto", 0, 2);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, video.Title, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            string channel = video.Relation.Length > 0 ? video.Channel + " · " + video.Relation : video.Channel;
            UiFactory.Label(text, channel, TextSize.Note, video.Figure != null ? Theme.MiTuboMineInk : Theme.MiTuboMuted, video.Figure != null ? FontStyles.Bold : FontStyles.Normal);
            UiFactory.Label(text, video.Views + " · " + video.When, TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            Space(frame.Body, 10f);
            if (video.IsNew)
            {
                Moves.FadeIn(card.gameObject);
            }
        }

        /// <summary>La fila de cortos: tres miniaturas altas con su título y sus vistas.</summary>
        private static void Shorts(Frame frame, IReadOnlyList<MiTuboCardView> shorts)
        {
            LifePresenter presenter = frame.Presenter;
            Kicker(frame.Body, presenter.Text("ui.mitubo.cortos").ToUpperInvariant(), Theme.MiTuboAccent);
            RectTransform row = Row(frame.Body, "Cortos", 12);
            if (ScrollForCapture == "cortos")
            {
                _captureTarget = row;
            }

            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            foreach (MiTuboCardView video in shorts)
            {
                RectTransform card = UiFactory.Column(row, "Corto", 0, 6);
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = UiFactory.RoundedImage(card.gameObject, Theme.MiTuboBack);
                string key = video.Key;
                button.onClick.AddListener(() => Watch(frame, key));
                Thumbnail(frame, card, video, 440f);
                UiFactory.Label(card, video.Title, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
                UiFactory.Label(card, video.Views, TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            }

            Space(frame.Body, 12f);
        }

        /// <summary>
        /// La miniatura: un cuadro del tono de su tema; arriba "NUEVO" si es nuevo, al medio la cara
        /// de quien lo subió (o el ícono del tema) y abajo a la derecha su largo, como en las apps.
        /// </summary>
        private static void Thumbnail(Frame frame, RectTransform parent, MiTuboCardView video, float height)
        {
            RectTransform thumb = UiFactory.Column(parent, "Miniatura", 14, 0, Theme.MiTuboThumb(video.CategoryId));
            thumb.gameObject.AddComponent<LayoutElement>().minHeight = height;
            VerticalLayoutGroup column = thumb.GetComponent<VerticalLayoutGroup>();
            column.childForceExpandHeight = true;

            RectTransform top = Row(thumb, "Arriba", 8);
            top.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            if (video.IsNew)
            {
                Badge(top, frame.Presenter.Text("ui.mitubo.nuevo"), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
            }

            if (video.Figure != null && video.CategoryIcon.Length > 0)
            {
                // El tema del video de tu gente, arriba a la derecha (la cara va al medio).
                UiFactory.Child(top, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Pieces.EmojiIcon(top, video.CategoryIcon, 56f);
            }

            RectTransform middle = Row(thumb, "Al medio", 0);
            HorizontalLayoutGroup middleLayout = middle.GetComponent<HorizontalLayoutGroup>();
            middleLayout.childForceExpandWidth = false;
            middleLayout.childAlignment = TextAnchor.MiddleCenter;
            if (video.Figure != null)
            {
                RectTransform photo = UiFactory.Column(middle, "Cara", 0, 0);
                LayoutElement size = photo.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.minWidth = height * 0.5f;
                size.flexibleWidth = 0;
                Pieces.Photo(photo, frame.Photo(video.Figure), false, (int)(height * 0.62f));
            }
            else if (video.CategoryIcon.Length > 0)
            {
                Pieces.EmojiIcon(middle, video.CategoryIcon, height * 0.36f);
            }

            RectTransform bottom = Row(thumb, "Abajo", 8);
            HorizontalLayoutGroup bottomLayout = bottom.GetComponent<HorizontalLayoutGroup>();
            bottomLayout.childForceExpandWidth = false;
            bottomLayout.childAlignment = TextAnchor.LowerRight;
            Badge(bottom, video.Length, Theme.MiTuboBadge, Theme.MiTuboBadgeInk);
        }

        /// <summary>Una cajita de letra chica (el largo del video, "NUEVO").</summary>
        private static void Badge(RectTransform parent, string text, Color back, Color ink)
        {
            RectTransform badge = UiFactory.Column(parent, "Cajita", 6, 0, back);
            badge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
            UiFactory.Label(badge, text, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
        }

        /// <summary>La cara del canal en su círculo: la foto carnet si es de tu gente, el ícono del tema si no.</summary>
        private static void Avatar(Frame frame, RectTransform parent, HomeMemberView? figure, string icon, float size)
        {
            if (figure != null)
            {
                RectTransform photo = UiFactory.Column(parent, "Cara", 0, 0);
                LayoutElement layout = photo.gameObject.AddComponent<LayoutElement>();
                layout.preferredWidth = layout.minWidth = size;
                layout.flexibleWidth = 0;
                Pieces.Photo(photo, frame.Photo(figure), false, (int)(size * 1.25f));
                return;
            }

            if (icon.Length > 0)
            {
                Pieces.IconTile(parent, icon, size, Theme.MiTuboSoft).GetComponent<LayoutElement>().flexibleWidth = 0;
            }
        }

        private static void Watch(Frame frame, string key)
        {
            frame.Presenter.WatchMiTubo(key);
            _panel = string.Empty;
            _answer = string.Empty;
            frame.Open(Page.Watch, key);
        }

        /// <summary>
        /// El video abierto: la miniatura grande, el título y sus vistas, el canal con Suscribirse,
        /// los botones (me gusta, compartir, apoyar), lo que pasó con tu último toque y los comentarios.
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
            Thumbnail(frame, frame.Body, video, 460f);
            UiFactory.Label(frame.Body, video.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold, Face.Title);
            UiFactory.Label(frame.Body, video.Views + " · " + video.When, TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);

            RectTransform channel = Row(frame.Body, "Canal", 16);
            HorizontalLayoutGroup channelLayout = channel.GetComponent<HorizontalLayoutGroup>();
            channelLayout.childForceExpandWidth = false;
            channelLayout.childAlignment = TextAnchor.MiddleLeft;
            Avatar(frame, channel, video.Figure, video.CategoryIcon, 96f);
            RectTransform who = UiFactory.Column(channel, "Quién", 0, 2);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(who, video.Channel, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(who, video.Relation.Length > 0 ? watch.Subscribers + " · " + video.Relation : watch.Subscribers, TextSize.Note, Theme.MiTuboMuted);
            if (watch.CanInteract)
            {
                string channelKey = video.ChannelKey;
                Button subscribe = UiFactory.MakeButton(channel, presenter.Text(watch.Subscribed ? "ui.mitubo.suscrito" : "ui.mitubo.suscribirse"),
                    watch.Subscribed ? Theme.MiTuboSoft : Theme.MiTuboInk, watch.Subscribed ? Theme.MiTuboInk : Theme.MiTuboBack, () =>
                    {
                        presenter.SubscribeMiTubo(channelKey);
                        frame.Open(Page.Watch, key);
                    }, TextSize.Note, 92, 12);
                subscribe.GetComponent<LayoutElement>().flexibleWidth = 0;
            }

            Space(frame.Body, 4f);
            Actions(frame, watch, key);
            if (watch.LockReason.Length > 0)
            {
                Note(frame.Body, "🔒 " + watch.LockReason);
            }

            if (_answer.Length > 0)
            {
                RectTransform answer = UiFactory.Column(frame.Body, "Lo que pasó", 18, 0, Theme.MiTuboMine);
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

        /// <summary>La fila de botones bajo el video: ♥ Me gusta con su número, Compartir y Apoyar (si se puede).</summary>
        private static void Actions(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform row = Row(frame.Body, "Botones", 10);
            string likes = (watch.Liked ? "♥ " : "♡ ") + presenter.Text("ui.mitubo.me_gusta") + " · " + watch.Likes;
            Button like = UiFactory.MakeButton(row, likes, watch.Liked ? Theme.MiTuboAccent : Theme.MiTuboSoft, watch.Liked ? Theme.MiTuboAccentInk : Theme.MiTuboInk, () =>
            {
                if (watch.CanInteract)
                {
                    presenter.LikeMiTubo(key);
                    frame.Open(Page.Watch, key);
                }
            }, TextSize.Note, 92, 8);
            like.interactable = watch.CanInteract;

            if (watch.Shared)
            {
                UiFactory.MakeButton(row, "✓ " + presenter.Text("ui.mitubo.compartido"), Theme.MiTuboSoft, Theme.MiTuboMuted, () => { }, TextSize.Note, 92, 8).interactable = false;
            }
            else if (watch.ShareTo.Count > 0)
            {
                PanelButton(frame, row, presenter.Text("ui.mitubo.compartir"), "compartir", key);
            }

            if (watch.Supported.Length > 0)
            {
                UiFactory.MakeButton(row, "✓ " + presenter.Text("ui.mitubo.apoyaste", watch.Supported), Theme.MiTuboMine, Theme.MiTuboMineInk, () => { }, TextSize.Note, 92, 8).interactable = false;
            }
            else if (watch.SupportAmounts.Count > 0)
            {
                PanelButton(frame, row, "$ " + presenter.Text("ui.mitubo.apoyar"), "apoyar", key);
            }
        }

        private static void PanelButton(Frame frame, RectTransform row, string text, string panel, string key)
        {
            bool open = _panel == panel;
            UiFactory.MakeButton(row, (open ? "• " : string.Empty) + text, open ? Theme.MiTuboInk : Theme.MiTuboSoft, open ? Theme.MiTuboBack : Theme.MiTuboInk, () =>
            {
                _panel = open ? string.Empty : panel;
                frame.Open(Page.Watch, key);
            }, TextSize.Note, 92, 8);
        }

        /// <summary>Compartir: tu gente con su cara; al tocar a alguien le llega por Mensajito.</summary>
        private static void SharePanel(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform panel = UiFactory.Column(frame.Body, "Compartir", 18, 10, Theme.MiTuboCard);
            if (ScrollForCapture == "compartir")
            {
                _captureTarget = panel;
            }

            Kicker(panel, presenter.Text("ui.mitubo.mandar_a").ToUpperInvariant());
            RectTransform? row = null;
            for (int i = 0; i < watch.ShareTo.Count; i++)
            {
                if (i % 3 == 0)
                {
                    row = Row(panel, "Gente", 12);
                    row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                }

                MiTuboContactView contact = watch.ShareTo[i];
                RectTransform person = UiFactory.Column(row!, "Persona", 0, 4);
                Button button = person.gameObject.AddComponent<Button>();
                button.targetGraphic = UiFactory.RoundedImage(person.gameObject, Theme.MiTuboCard);
                button.onClick.AddListener(() =>
                {
                    presenter.ShareMiTubo(key, contact.Id);
                    _panel = string.Empty;
                    _answer = "✓ " + presenter.Text("ui.mitubo.se_lo_mandaste", contact.Name);
                    frame.Changed();
                    frame.Open(Page.Watch, key);
                });
                if (contact.Figure != null)
                {
                    Pieces.Photo(person, frame.Photo(contact.Figure), false, 200);
                }

                UiFactory.Label(person, contact.Name, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold).alignment = TextAlignmentOptions.Top;
            }

            Moves.FadeIn(panel.gameObject);
        }

        /// <summary>Apoyar: los montos de hoy en tu país; abajo, cuánto le llega (el 70 %).</summary>
        private static void SupportPanel(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform panel = UiFactory.Column(frame.Body, "Apoyar", 18, 10, Theme.MiTuboMine);
            Kicker(panel, presenter.Text("ui.mitubo.apoyar_a", watch.Video.Channel).ToUpperInvariant(), Theme.MiTuboMineInk);
            RectTransform row = Row(panel, "Montos", 12);
            for (int i = 0; i < watch.SupportAmounts.Count; i++)
            {
                int index = i;
                UiFactory.MakeButton(row, watch.SupportAmounts[i], Theme.MiTuboCard, Theme.MiTuboInk, () =>
                {
                    bool done = presenter.SupportMiTubo(key, index);
                    _panel = string.Empty;
                    _answer = done ? "✓ " + presenter.Text("ui.mitubo.apoyo_listo") : "× " + presenter.Text("ui.mitubo.no_alcanza");
                    frame.Changed();
                    frame.Open(Page.Watch, key);
                }, TextSize.Body, 92, 10);
            }

            UiFactory.Label(panel, presenter.Text("ui.mitubo.apoyo_nota"), TextSize.Note, Theme.MiTuboMineInk);
            Moves.FadeIn(panel.gameObject);
        }

        /// <summary>
        /// Los comentarios: cuántos hay, las tres formas de comentar (si puedes) y la lista: el tuyo
        /// en amarillo con lo que te contestó, tu gente con su cara, desconocidos con su @ (los feos
        /// con ⚠) y cuántos más hay.
        /// </summary>
        private static void Comments(Frame frame, MiTuboWatchView watch, string key)
        {
            LifePresenter presenter = frame.Presenter;
            Space(frame.Body, 8f);
            TextMeshProUGUI header = UiFactory.Label(frame.Body, presenter.Text("ui.mitubo.comentarios") + " · " + watch.CommentCount, TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Bold, Face.Title);
            if (ScrollForCapture == "comentarios")
            {
                _captureTarget = header.rectTransform;
            }

            if (watch.CanComment)
            {
                RectTransform write = UiFactory.Column(frame.Body, "Comentar", 18, 8, Theme.MiTuboCard);
                Kicker(write, presenter.Text("ui.mitubo.que_le_dices").ToUpperInvariant());
                for (int i = 0; i < watch.Tones.Count; i++)
                {
                    int index = i;
                    UiFactory.MakeButton(write, "“" + watch.Tones[i] + "”", Theme.MiTuboSoft, Theme.MiTuboInk, () =>
                    {
                        presenter.CommentMiTubo(key, index);
                        frame.Changed();
                        frame.Open(Page.Watch, key);
                    }, TextSize.Note, 92, 10);
                }
            }

            if (watch.Comments.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.mitubo.sin_comentarios"), TextSize.Note, Theme.MiTuboMuted);
            }

            foreach (MiTuboCommentView comment in watch.Comments)
            {
                Comment(frame, watch, comment);
            }

            if (watch.MoreComments > 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.mitubo.mas_comentarios", watch.MoreComments), TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            }
        }

        private static void Comment(Frame frame, MiTuboWatchView watch, MiTuboCommentView comment)
        {
            LifePresenter presenter = frame.Presenter;
            Color back = comment.IsYours ? Theme.MiTuboMine : comment.IsRude ? Theme.MiTuboBad : Theme.MiTuboCard;
            RectTransform card = Row(frame.Body, "Comentario", 14);
            UiFactory.RoundedImage(card.gameObject, back).raycastTarget = false;
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            if (comment.Figure != null)
            {
                Avatar(frame, card, comment.Figure, string.Empty, 80f);
            }
            else
            {
                // Un desconocido: la inicial de su @ en su cuadro, como las apps cuando no hay foto.
                RectTransform initial = UiFactory.Column(card, "Inicial", 0, 0, comment.IsRude ? Theme.MiTuboBadInk : Theme.MiTuboSoft);
                LayoutElement size = initial.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.minWidth = size.preferredHeight = size.minHeight = 80f;
                size.flexibleWidth = 0;
                initial.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                string letter = comment.Author.Length > 1 ? comment.Author.Substring(1, 1).ToUpperInvariant() : "?";
                UiFactory.Label(initial, letter, TextSize.Emphasis, comment.IsRude ? Theme.MiTuboBack : Theme.MiTuboInk, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
            }

            RectTransform text = UiFactory.Column(card, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string who = comment.Relation.Length > 0 && comment.Relation != comment.Author ? comment.Author + " · " + comment.Relation : comment.Author;
            if (comment.When.Length > 0)
            {
                who += " · " + comment.When;
            }

            Color ink = comment.IsYours ? Theme.MiTuboMineInk : Theme.MiTuboInk;
            UiFactory.Label(text, who, TextSize.Note, comment.IsYours ? Theme.MiTuboMineInk : Theme.MiTuboMuted, FontStyles.Bold);
            UiFactory.Label(text, (comment.IsRude ? "⚠ " : string.Empty) + comment.Text, TextSize.Body, comment.IsRude ? Theme.MiTuboBadInk : ink);
            if (comment.Likes > 0)
            {
                UiFactory.Label(text, "♥ " + comment.Likes, TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            }

            if (comment.Reply.Length > 0)
            {
                RectTransform reply = UiFactory.Column(text, "Respuesta", 14, 4, Theme.MiTuboCard);
                UiFactory.Label(reply, watch.Video.Channel, TextSize.Note, Theme.MiTuboAccent, FontStyles.Bold);
                UiFactory.Label(reply, comment.Reply, TextSize.Body, Theme.MiTuboInk);
                Moves.FadeIn(reply.gameObject);
            }

            Space(frame.Body, 6f);
        }

        /// <summary>
        /// Tú: las horas que llevas viendo este mes (número grande), a cuántos canales sigues, lo
        /// que más miras con su barra y su porcentaje escrito, y tu canal (viene con el paquete
        /// Creador de contenido: el aviso sale una vez, sin insistir).
        /// </summary>
        private static void DrawProfile(Frame frame, MiTuboView view)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform hours = UiFactory.Column(frame.Body, "Horas", 24, 6, Theme.MiTuboCard);
            Kicker(hours, presenter.Text("ui.mitubo.viste").ToUpperInvariant());
            UiFactory.Label(hours, view.MonthHours, TextSize.Amount, Theme.MiTuboInk, FontStyles.Bold, Face.Title);
            UiFactory.Label(hours, view.Following == 1 ? presenter.Text("ui.mitubo.sigues_uno", view.FollowingPeople) : presenter.Text("ui.mitubo.sigues", view.Following, view.FollowingPeople), TextSize.Note, Theme.MiTuboMuted);

            Space(frame.Body, 6f);
            Kicker(frame.Body, presenter.Text("ui.mitubo.lo_que_mas_ves").ToUpperInvariant());
            if (view.MostWatched.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.mitubo.nada_visto"), TextSize.Note, Theme.MiTuboMuted);
            }

            foreach (MiTuboChipView chip in view.MostWatched)
            {
                RectTransform row = Row(frame.Body, "Tema", 14);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                if (chip.Icon.Length > 0)
                {
                    Pieces.IconTile(row, chip.Icon, 80f, Theme.MiTuboSoft).GetComponent<LayoutElement>().flexibleWidth = 0;
                }

                RectTransform text = UiFactory.Column(row, "Texto", 0, 4);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(text, chip.Name + " · " + chip.Percent + " %", TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
                Pieces.Meter(text, chip.Percent / 100f, RowTone.Normal);
            }

            if (!view.HasAccount)
            {
                return;
            }

            Space(frame.Body, 10f);
            if (_lockOpen)
            {
                RectTransform note = UiFactory.Column(frame.Body, "Tu canal", 22, 8, Theme.MiTuboMine);
                UiFactory.Label(note, "🔒 " + presenter.Text("ui.mitubo.canal_paquete"), TextSize.Body, Theme.MiTuboMineInk, FontStyles.Bold);
                UiFactory.Label(note, presenter.Text("ui.mitubo.canal_paquete_nota"), TextSize.Note, Theme.MiTuboMineInk);
                Moves.FadeIn(note.gameObject);
                _lockOpen = false;
            }
            else if (view.ShowLock)
            {
                UiFactory.MakeButton(frame.Body, "+ " + presenter.Text("ui.mitubo.crear_canal"), Theme.MiTuboSoft, Theme.MiTuboInk, () =>
                {
                    presenter.SeeMiTuboLock();
                    _lockOpen = true;
                    frame.Open(Page.Profile, string.Empty);
                }, TextSize.Body, 92, 14);
            }
        }

        private static void Note(RectTransform parent, string text)
        {
            RectTransform note = UiFactory.Column(parent, "Nota", 20, 0, Theme.MiTuboSoft);
            UiFactory.Label(note, text, TextSize.Note, Theme.MiTuboInk);
        }

        /// <summary>Un rótulo chico en mayúsculas, en la letra de máquina.</summary>
        private static void Kicker(RectTransform parent, string text, Color? color = null)
        {
            UiFactory.Label(parent, text, TextSize.Note, color ?? Theme.MiTuboMuted, FontStyles.Bold, Face.Mono);
        }

        private static RectTransform Row(RectTransform parent, string name, float spacing)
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
