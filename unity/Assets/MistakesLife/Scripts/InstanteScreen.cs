#nullable enable

using System;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Instante, la app de fotos del celular (bocetos aprobados el 30-11-2026:
    /// https://claude.ai/artifact/3acDLxDweakhATfs3X7rXE). Tiene su propia identidad, como las apps
    /// de verdad, y sigue el modo del juego: en modo oscuro "Revelado" (café tinta, papel de foto y
    /// rojo tomate) y en modo claro "Postal" (claro, azul cobalto y amarillo); nunca negro.
    /// Cuatro páginas: Inicio (tus fotos y sus me gusta), Subir (lo que te pasó: eliges texto y quién
    /// la ve), Avisos (quién te dio me gusta, y escribirle por Mensajito) y Tu perfil (tu huella:
    /// lo que vería una empresa, y archivar). Regla: aquí no se decide nada; se dibuja lo que da
    /// <see cref="LifePresenter.Instante"/> y se le pasan los toques.
    /// </summary>
    public static class InstanteScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = "app.instante";

        /// <summary>Las páginas de la app.</summary>
        public enum Page
        {
            Home,
            Upload,
            Notices,
            Profile,
        }

        /// <summary>Lo que el celular le presta a Instante para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, LifePresenter presenter, Action<string> prepare, Action<Page> open, Action changed, Action<int> openChat,
                Func<YearPhotoView, Texture?>? picture = null, Func<int, Texture?>? face = null)
            {
                Body = body;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Changed = changed;
                OpenChat = openChat;
                Picture = picture;
                Face = face;
            }

            /// <summary>Saca la foto 3D de una foto con lugar (la del carrete), o null si no se puede.</summary>
            public Func<YearPhotoView, Texture?>? Picture { get; }

            /// <summary>La cara de carnet de una persona, para los comentarios.</summary>
            public Func<int, Texture?>? Face { get; }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            public LifePresenter Presenter { get; }

            /// <summary>Limpia la pantalla y pone la barra con el título y los colores de Instante.</summary>
            public Action<string> Prepare { get; }

            /// <summary>Abre otra página de Instante.</summary>
            public Action<Page> Open { get; }

            /// <summary>Avisa a la vida que algo cambió (los globos rojos).</summary>
            public Action Changed { get; }

            /// <summary>Abre la conversación de Mensajito con esa persona.</summary>
            public Action<int> OpenChat { get; }
        }

        /// <summary>El texto elegido en Subir (-1 sin texto) y para quién; se recuerdan mientras eliges.</summary>
        private static int _caption;
        private static bool _public = true;

        /// <summary>Si Tu perfil se ve como lo ve tu jefe o jefa (idea 65): solo lo que subiste para todos.</summary>
        private static bool _asBoss;

        /// <summary>Solo para las capturas: deja el perfil mirado como lo ve tu jefe o jefa.</summary>
        public static bool AsBossForCapture
        {
            set => _asBoss = value;
        }

        /// <summary>Ancho de la cara en un comentario.</summary>
        private const int CommentFace = 56;

        /// <summary>Dibuja una página de Instante.</summary>
        public static void Draw(Frame frame, Page page)
        {
            InstanteView? view = frame.Presenter.Instante();
            frame.Prepare(frame.Presenter.Text(AppId));
            if (view == null)
            {
                UiFactory.Label(frame.Body, frame.Presenter.Text("ui.instante.sin_cuenta"), TextSize.Body, Theme.InstanteMuted);
                return;
            }

            Tabs(frame, view, page);
            switch (page)
            {
                case Page.Upload:
                    DrawUpload(frame, view);
                    break;
                case Page.Notices:
                    DrawNotices(frame, view);
                    break;
                case Page.Profile:
                    DrawProfile(frame, view);
                    break;
                default:
                    DrawHome(frame, view);
                    break;
            }
        }

        /// <summary>Las cuatro páginas arriba; la abierta va en el color de Instante, en negrita y con un punto (nunca solo el color).</summary>
        private static void Tabs(Frame frame, InstanteView view, Page current)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform tabs = Row(frame.Body, "Páginas", 10);
            Tab(frame, tabs, presenter.Text("ui.instante.inicio"), Page.Home, current);
            Tab(frame, tabs, presenter.Text("ui.instante.subir") + Count(view.Offers.Count), Page.Upload, current);
            Tab(frame, tabs, presenter.Text("ui.instante.avisos") + Count(view.Unseen), Page.Notices, current);
            Tab(frame, tabs, presenter.Text("ui.instante.perfil"), Page.Profile, current);
            Space(frame.Body, 12f);
        }

        private static string Count(int n) => n > 0 ? " · " + n : string.Empty;

        private static void Tab(Frame frame, RectTransform row, string text, Page page, Page current)
        {
            bool chosen = page == current;
            Button tab = UiFactory.MakeButton(row, chosen ? "• " + text : text, chosen ? Theme.InstanteAccent : Theme.InstanteCard,
                chosen ? Theme.InstanteAccentInk : Theme.InstanteInk, () => frame.Open(page), TextSize.Note, 92, 8);
            tab.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>Inicio: si hay fotos por subir, el aviso para subirlas; después tus fotos, la más nueva primero.</summary>
        private static void DrawHome(Frame frame, InstanteView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (view.Offers.Count > 0)
            {
                RectTransform card = UiFactory.Column(frame.Body, "Por subir", 24, 8, Theme.InstanteCard);
                UiFactory.Label(card, presenter.Text("ui.instante.recien_paso"), TextSize.Note, Theme.InstanteMuted, FontStyles.Bold);
                UiFactory.Label(card, view.Offers[0].Photo, TextSize.Body, Theme.InstanteInk);
                UiFactory.MakeButton(card, presenter.Text("ui.instante.subirla"), Theme.InstanteAccent, Theme.InstanteAccentInk, () => frame.Open(Page.Upload));
                Space(frame.Body, 12f);
            }

            if (view.Posts.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.instante.sin_fotos"), TextSize.Body, Theme.InstanteMuted);
                return;
            }

            foreach (InstantPostView post in view.Posts)
            {
                if (post.Archived)
                {
                    continue;
                }

                RectTransform card = UiFactory.Column(frame.Body, "Foto", 20, 10, Theme.InstanteCard);
                UiFactory.Label(card, presenter.Text("ui.instante.tu_foto") + " · " + post.When, TextSize.Note, Theme.InstanteMuted, FontStyles.Bold, Face.Mono);
                Photo(frame, card, post, 360f);
                if (post.Caption.Length > 0)
                {
                    UiFactory.Label(card, post.Caption, TextSize.Body, Theme.InstanteInk);
                }

                UiFactory.Label(card, Audience(presenter, post.IsPublic), TextSize.Note, Theme.InstanteMuted, FontStyles.Normal, Face.Mono);
                UiFactory.Label(card, post.LikedBy.Length > 0 ? "♥ " + post.LikedBy : presenter.Text("ui.instante.sin_me_gusta"), TextSize.Note,
                    post.LikedBy.Length > 0 ? Theme.InstanteInk : Theme.InstanteMuted);
                DrawComments(frame, card, post);
                Space(frame.Body, 10f);
            }
        }

        /// <summary>Subir: la foto de lo que te pasó, los tres textos (o sin texto), para quién y los dos botones.</summary>
        private static void DrawUpload(Frame frame, InstanteView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (view.Offers.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.instante.nada_por_subir"), TextSize.Body, Theme.InstanteMuted);
                return;
            }

            InstantOfferView offer = view.Offers[0];
            if (_caption >= offer.Captions.Count)
            {
                _caption = 0;
            }

            UiFactory.Label(frame.Body, presenter.Text("ui.instante.recien_paso") + " · " + offer.When, TextSize.Note, Theme.InstanteMuted, FontStyles.Bold, Face.Mono);
            Photo(frame.Body, offer.PhotoId, offer.Photo, 420f);
            Space(frame.Body, 12f);

            UiFactory.Label(frame.Body, presenter.Text("ui.instante.que_escribes"), TextSize.Body, Theme.InstanteInk, FontStyles.Bold);
            for (int i = -1; i < offer.Captions.Count; i++)
            {
                int index = i;
                string text = i < 0 ? presenter.Text("ui.instante.sin_texto") : offer.Captions[i];
                Choice(frame.Body, text, _caption == index, () =>
                {
                    _caption = index;
                    frame.Open(Page.Upload);
                });
            }

            Space(frame.Body, 12f);
            UiFactory.Label(frame.Body, presenter.Text("ui.instante.quien_la_ve"), TextSize.Body, Theme.InstanteInk, FontStyles.Bold);
            RectTransform who = Row(frame.Body, "Quién la ve", 12);
            Choice(who, presenter.Text("ui.instante.todos"), _public, () =>
            {
                _public = true;
                frame.Open(Page.Upload);
            });
            Choice(who, presenter.Text("ui.instante.tu_gente"), !_public, () =>
            {
                _public = false;
                frame.Open(Page.Upload);
            });

            Space(frame.Body, 12f);
            RectTransform note = UiFactory.Column(frame.Body, "Huella", 20, 6, Theme.InstanteNote);
            string warning = _public && offer.WeighsOnHiring ? "ui.instante.aviso_pesa" : "ui.instante.aviso_huella";
            UiFactory.Label(note, "! " + presenter.Text(warning), TextSize.Note, Theme.InstanteWarning);

            Space(frame.Body, 16f);
            RectTransform buttons = Row(frame.Body, "Botones", 14);
            UiFactory.MakeButton(buttons, presenter.Text("ui.instante.ahora_no"), Theme.InstanteCard, Theme.InstanteInk, () =>
            {
                presenter.SkipInstant(offer.Index);
                frame.Changed();
                frame.Open(Page.Home);
            });
            UiFactory.MakeButton(buttons, presenter.Text("ui.instante.subir_foto"), Theme.InstanteAccent, Theme.InstanteAccentInk, () =>
            {
                presenter.PublishInstant(offer.Index, _caption, _public);
                _caption = 0;
                frame.Changed();
                frame.Open(Page.Home);
            });
        }

        /// <summary>Avisos: quién te dio me gusta, qué es para ti y en qué foto; los nuevos dicen "Nuevo". Al abrirlos quedan vistos.</summary>
        private static void DrawNotices(Frame frame, InstanteView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (view.Notices.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.instante.sin_avisos"), TextSize.Body, Theme.InstanteMuted);
                return;
            }

            foreach (InstantNoticeView notice in view.Notices)
            {
                RectTransform card = UiFactory.Column(frame.Body, "Aviso", 20, 8, Theme.InstanteCard);
                string who = notice.Relation.Length > 0 && notice.Relation != notice.Name ? notice.Name + " · " + notice.Relation : notice.Name;
                UiFactory.Label(card, (notice.IsNew ? presenter.Text("ui.instante.nuevo") + " · " : string.Empty) + notice.When, TextSize.Note,
                    notice.IsNew ? Theme.InstanteAccent : Theme.InstanteMuted, notice.IsNew ? FontStyles.Bold : FontStyles.Normal, Face.Mono);
                UiFactory.Label(card, who, TextSize.Body, Theme.InstanteInk, FontStyles.Bold);
                UiFactory.Label(card, presenter.Text("ui.instante.le_gusto") + " " + notice.Photo, TextSize.Note, Theme.InstanteInk);
                if (notice.CanWrite)
                {
                    int personId = notice.PersonId;
                    UiFactory.MakeButton(card, presenter.Text("ui.instante.escribirle"), Theme.InstanteCard, Theme.InstanteAccent, () => frame.OpenChat(personId));
                }

                Space(frame.Body, 8f);
            }

            if (view.Unseen > 0)
            {
                presenter.SeeInstantLikes();
                frame.Changed();
            }
        }

        /// <summary>Tu perfil: cuántas fotos y cuánta gente las ve, tu huella y cada foto con lo que puedes hacer con ella.</summary>
        private static void DrawProfile(Frame frame, InstanteView view)
        {
            LifePresenter presenter = frame.Presenter;
            UiFactory.Label(frame.Body, view.Posts.Count + " " + presenter.Text("ui.instante.fotos") + " · " + view.Viewers + " " + presenter.Text("ui.instante.te_ven"),
                TextSize.Body, Theme.InstanteInk, FontStyles.Bold, Face.Mono);
            Space(frame.Body, 12f);

            RectTransform footprint = UiFactory.Column(frame.Body, "Tu huella", 22, 8, Theme.InstanteNote);
            UiFactory.Label(footprint, presenter.Text("ui.instante.huella"), TextSize.Body, Theme.InstanteInk, FontStyles.Bold);
            if (view.Footprint.Count == 0)
            {
                UiFactory.Label(footprint, presenter.Text("ui.instante.huella_limpia"), TextSize.Note, Theme.InstanteInk);
            }
            else
            {
                UiFactory.Label(footprint, presenter.Text("ui.instante.huella_pesa"), TextSize.Note, Theme.InstanteWarning);
                foreach (string photo in view.Footprint)
                {
                    UiFactory.Label(footprint, "! " + photo, TextSize.Note, Theme.InstanteWarning);
                }
            }

            UiFactory.Label(footprint, presenter.Text("ui.instante.archivar_nota"), TextSize.Note, Theme.InstanteMuted);
            Space(frame.Body, 12f);

            // Idea 65: ver tu perfil como lo ve tu jefe o jefa (de "Ver como" de Facebook).
            if (view.Boss.Length == 0)
            {
                _asBoss = false;
            }
            else
            {
                UiFactory.MakeButton(frame.Body, _asBoss ? presenter.Text("ui.instante.ver_como.volver") : presenter.Text("ui.instante.ver_como", view.Boss),
                    _asBoss ? Theme.InstanteAccent : Theme.InstanteCard, _asBoss ? Theme.InstanteAccentInk : Theme.InstanteInk, () =>
                    {
                        _asBoss = !_asBoss;
                        frame.Open(Page.Profile);
                    });
                Space(frame.Body, 12f);
            }

            if (_asBoss)
            {
                DrawAsBoss(frame, view);
                return;
            }

            foreach (InstantPostView post in view.Posts)
            {
                RectTransform card = UiFactory.Column(frame.Body, "Foto", 20, 8, Theme.InstanteCard);
                UiFactory.Label(card, post.Photo, TextSize.Note, Theme.InstanteInk, FontStyles.Bold);
                string state = post.Archived ? presenter.Text("ui.instante.archivada") : Audience(presenter, post.IsPublic);
                UiFactory.Label(card, state + " · " + post.When + " · " + post.Likes + " " + presenter.Text("ui.instante.me_gusta"), TextSize.Note, Theme.InstanteMuted, FontStyles.Normal, Face.Mono);
                if (post.Archived)
                {
                    continue;
                }

                RectTransform buttons = Row(card, "Botones", 12);
                int index = post.Index;
                bool isPublic = post.IsPublic;
                UiFactory.MakeButton(buttons, presenter.Text(isPublic ? "ui.instante.solo_tu_gente" : "ui.instante.para_todos"), Theme.InstanteCard, Theme.InstanteInk, () =>
                {
                    presenter.SetInstantPublic(index, !isPublic);
                    frame.Open(Page.Profile);
                }, TextSize.Note, 92, 8);
                UiFactory.MakeButton(buttons, presenter.Text("ui.instante.archivar"), Theme.InstanteCard, Theme.InstanteInk, () =>
                {
                    presenter.ArchiveInstant(index);
                    frame.Open(Page.Profile);
                }, TextSize.Note, 92, 8);
                Space(frame.Body, 6f);
            }
        }

        /// <summary>
        /// Lo que comentó tu gente (cara, nombre y texto) y, si es para todos y tu jefe o jefa te
        /// sigue, el aviso de que la vio (con "!", no solo el color).
        /// </summary>
        private static void DrawComments(Frame frame, RectTransform card, InstantPostView post)
        {
            foreach (InstantCommentView comment in post.Comments)
            {
                RectTransform line = Row(card, "Comentario", 12);
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                Pieces.Carnet(line, frame.Face?.Invoke(comment.PersonId), CommentFace);
                TextMeshProUGUI words = UiFactory.Label(line, "<b>" + comment.Who + "</b> " + comment.Text, TextSize.Note, Theme.InstanteInk);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (post.BossSaw.Length > 0)
            {
                RectTransform note = UiFactory.Column(card, "La vio tu jefatura", 14, 0, Theme.InstanteNote);
                UiFactory.Label(note, "! " + post.BossSaw, TextSize.Note, Theme.InstanteWarning, FontStyles.Bold);
            }
        }

        /// <summary>Tu perfil como lo ve tu jefe o jefa: solo las fotos para todos sin archivar, con la foto.</summary>
        private static void DrawAsBoss(Frame frame, InstanteView view)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform banner = UiFactory.Column(frame.Body, "Como lo ve", 18, 6, Theme.InstanteNote);
            UiFactory.Label(banner, presenter.Text("ui.instante.ver_como.aviso", view.Boss), TextSize.Note, Theme.InstanteInk, FontStyles.Bold);
            Space(frame.Body, 10f);
            bool any = false;
            foreach (InstantPostView post in view.Posts)
            {
                if (!post.IsPublic || post.Archived)
                {
                    continue;
                }

                any = true;
                RectTransform card = UiFactory.Column(frame.Body, "Foto", 20, 10, Theme.InstanteCard);
                Photo(frame, card, post, 300f);
                if (post.WeighsOnHiring)
                {
                    UiFactory.Label(card, "! " + presenter.Text("ui.instante.huella_pesa"), TextSize.Note, Theme.InstanteWarning);
                }

                Space(frame.Body, 8f);
            }

            if (!any)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.instante.ver_como.nada"), TextSize.Body, Theme.InstanteMuted);
            }
        }

        private static string Audience(LifePresenter presenter, bool isPublic) =>
            presenter.Text(isPublic ? "ui.instante.la_ven_todos" : "ui.instante.la_ve_tu_gente");

        /// <summary>
        /// La foto: un cuadro con marco de papel de foto, de un tono que no cambia para cada foto, y abajo
        /// lo que se ve en ella. (La imagen sacada de la escena 3D llega en una parte siguiente.)
        /// </summary>
        private static void Photo(Frame frame, RectTransform parent, InstantPostView post, float height)
        {
            Texture? picture = post.Scene == null ? null : frame.Picture?.Invoke(post.Scene);
            if (picture == null)
            {
                Photo(parent, post.PhotoId, post.Photo, height);
                return;
            }

            // La foto sacada de la escena 3D (el bar con tu gente), con su marco de papel de foto.
            RectTransform paper = UiFactory.Column(parent, "Marco de la foto", 14, 8, Theme.InstantePhotoFrame);
            Pieces.Photo(paper, picture, false, (int)height);
            UiFactory.Label(paper, post.Photo, TextSize.Note, Theme.InstanteCaptionInk);
        }

        private static void Photo(RectTransform parent, string photoId, string what, float height)
        {
            RectTransform frame = UiFactory.Column(parent, "Marco de la foto", 14, 0, Theme.InstantePhotoFrame);
            RectTransform picture = UiFactory.Column(frame, "Foto", 18, 0, Theme.InstantePhoto(photoId));
            VerticalLayoutGroup layout = picture.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
            {
                layout.childAlignment = TextAnchor.LowerLeft;
            }

            picture.gameObject.AddComponent<LayoutElement>().minHeight = height;
            RectTransform caption = UiFactory.Column(picture, "Qué se ve", 14, 0, Theme.InstanteCaptionBack);
            UiFactory.Label(caption, what, TextSize.Note, Theme.InstanteCaptionInk);
        }

        /// <summary>Una opción para elegir: la elegida va en el color de Instante, en negrita y con ✓ (nunca solo el color).</summary>
        private static void Choice(RectTransform parent, string text, bool chosen, Action pick)
        {
            Button button = UiFactory.MakeButton(parent, (chosen ? "✓ " : string.Empty) + text, chosen ? Theme.InstanteChosen : Theme.InstanteCard,
                Theme.InstanteInk, () => pick(), TextSize.Body, 92, 14);
            button.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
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
