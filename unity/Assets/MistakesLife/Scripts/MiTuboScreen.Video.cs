#nullable enable

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// MiTubo parte 3, "después de subir" (boceto v3, sección 3, aprobado por Isaias el
    /// 11-12-2026): la página de tu video. Arriba tu miniatura con cómo va, el contador grande de
    /// vistas, los avisos apilados (quién lo compartió o comentó, la meta en amarillo con su
    /// timbre, tu jefatura en rojo para que no pase de largo), qué hacer si nadie lo vio
    /// (mandarlo por Mensajito o cambiar la miniatura) y dos pestañas: los comentarios con sus
    /// filtros (Todos, Tu gente, Por revisar) y las estadísticas fáciles de leer. Responder o
    /// revisar un comentario abre la carta al centro con el fondo oscurecido (regla de cartas del
    /// 11-12-2026): opciones en cajas con lo bueno y lo malo, la que conviene con su franja, el
    /// dado y Confirmar. Aquí no se decide nada: se dibuja lo que da
    /// <see cref="LifePresenter.MiTuboOwnVideo"/> y se le pasan los toques.
    /// </summary>
    public static partial class MiTuboScreen
    {
        private const string TabComments = "comentarios";
        private const string TabStats = "estadisticas";
        private const string FilterAll = "todos";
        private const string FilterPeople = "gente";
        private const string FilterReview = "revisar";

        /// <summary>Cuántos avisos se muestran apilados (el resto queda en "y N más").</summary>
        private const int NewsShown = 4;

        /// <summary>La pestaña abierta de tu video.</summary>
        private static string _videoTab = TabComments;

        /// <summary>El filtro de comentarios.</summary>
        private static string _commentFilter = FilterAll;

        /// <summary>Qué hoja está abierta en "nadie lo vio": "compartir", "miniatura" o ninguna.</summary>
        private static string _videoPanel = string.Empty;

        /// <summary>El comentario cuya carta está abierta (-1: ninguna) y la opción elegida en ella.</summary>
        private static int _cardComment = -1;

        private static string _cardChoice = string.Empty;

        /// <summary>La capa oscura de la carta (se cierra al volver a dibujar).</summary>
        private static RectTransform? _shade;

        /// <summary>Para las capturas: abre tu video en una pestaña, con un filtro y, si se pide, la carta de un comentario.</summary>
        public static void MyVideoForCapture(bool stats, bool review, int card, string panel = "")
        {
            _videoTab = stats ? TabStats : TabComments;
            _commentFilter = review ? FilterReview : FilterAll;
            _cardComment = card;
            _cardChoice = string.Empty;
            _videoPanel = panel;
        }

        /// <summary>Abre tu video desde tu canal o desde ¡Subido!.</summary>
        private static void OpenMyVideo(Frame frame, int index)
        {
            _videoTab = TabComments;
            _commentFilter = FilterAll;
            _videoPanel = string.Empty;
            _cardComment = -1;
            frame.Open(Page.MyVideo, index.ToString(CultureInfo.InvariantCulture));
        }

        private static void CloseCard()
        {
            if (_shade != null)
            {
                Object.Destroy(_shade.gameObject);
                _shade = null;
            }
        }

        /// <summary>Dibuja tu video número <paramref name="key"/>.</summary>
        private static void DrawMyVideo(Frame frame, string key)
        {
            LifePresenter presenter = frame.Presenter;
            int index = int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : -1;
            MiTuboVideoPageView? page = presenter.MiTuboOwnVideo(index);
            MiTuboChannelView? channel = presenter.MiTuboChannel();
            if (page == null || channel == null)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.sin_videos_propios"));
                return;
            }

            RectTransform thumb = OwnThumb(frame, frame.Body, page.Card.CategoryId, channel.Me, page.Card.With, page.Card.Thumbnail, page.Card.BigText, page.Card.Title, WideHeight, null);
            Corner(thumb, page.Status, new Vector2(0f, 0f), new Vector2(14f, 14f));
            UiFactory.Label(frame.Body, page.Card.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);

            Counter(frame, page);
            News(frame, page);
            if (page.Nobody)
            {
                Nobody(frame, page, channel.Me, key);
            }

            RectTransform tabs = Row(frame.Body, "Pestañas", 0);
            if (_scrollWanted == "pestanas")
            {
                _scrollTarget = tabs;
            }

            Tab(tabs, presenter.Text("ui.mitubo.tv.comentarios", page.Comments.ToString("N0", Culture)), _videoTab == TabComments, () =>
            {
                _videoTab = TabComments;
                frame.Open(Page.MyVideo, key);
            });
            Tab(tabs, presenter.Text("ui.mitubo.tv.estadisticas"), _videoTab == TabStats, () =>
            {
                _videoTab = TabStats;
                frame.Open(Page.MyVideo, key);
            });

            if (_videoTab == TabStats)
            {
                Stats(frame, page, key);
            }
            else
            {
                OwnComments(frame, page, key);
            }

            Space(frame.Body, 24f);

            // Los avisos quedan vistos después de mostrarlos una vez con su marca de NUEVO.
            if (page.Card.NewNews > 0)
            {
                presenter.SeeMiTuboOwnVideo(index);
                frame.Changed();
            }

            if (_cardComment >= 0)
            {
                MiTuboOwnCommentView? comment = page.CommentList.FirstOrDefault(c => c.Index == _cardComment);
                if (comment != null && comment.Options.Count > 0)
                {
                    OpenCommentCard(frame, page, comment, key);
                }
                else
                {
                    _cardComment = -1;
                }
            }
        }

        /// <summary>Una pestaña: su nombre y una raya abajo, gruesa y de color en la abierta (distinta de los filtros, que son pastillas).</summary>
        private static void Tab(RectTransform row, string text, bool on, UnityEngine.Events.UnityAction onClick)
        {
            Button tap = TapArea(row, text, onClick);
            LayoutElement size = tap.GetComponent<LayoutElement>();
            size.minWidth = 0f;
            size.preferredWidth = 1f;
            size.flexibleWidth = 1f;
            VerticalLayoutGroup column = tap.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.LowerCenter;
            column.spacing = 18;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            TextMeshProUGUI label = UiFactory.Label(tap.transform, text, TextSize.Body, on ? Theme.MiTuboInk : Theme.MiTuboMuted, on ? FontStyles.Bold : FontStyles.Normal);
            label.alignment = TextAlignmentOptions.Bottom;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform line = UiFactory.Child(tap.transform, "Raya");
            Image image = line.gameObject.AddComponent<Image>();
            image.color = on ? Theme.MiTuboAccent : Theme.MiTuboSoft;
            image.raycastTarget = false;
            LayoutElement lineSize = line.gameObject.AddComponent<LayoutElement>();
            lineSize.minHeight = lineSize.preferredHeight = on ? 8f : 4f;
        }

        /// <summary>El contador: VISTAS en grande, y abajo me gusta, comentarios y suscriptores que trajo; y cómo va contra lo normal.</summary>
        private static void Counter(Frame frame, MiTuboVideoPageView page)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = Card(frame.Body, "Contador", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(card, presenter.Text("ui.mitubo.tv.vistas"));
            UiFactory.Label(card, page.ViewsBig, TextSize.Score, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            RectTransform row = Row(card, "Cifras", 22);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Icons.Place(row, "mitubo.megusta", 40f, Theme.MiTuboMuted);
            UiFactory.Label(row, page.Likes.ToString("N0", Culture), TextSize.Body, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            Pieces.EmojiIcon(row, "💬", 36f);
            UiFactory.Label(row, page.Comments.ToString("N0", Culture), TextSize.Body, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            Icons.Place(row, "mitubo.suscripciones", 40f, Theme.MiTuboMuted);
            UiFactory.Label(row, page.Subscribers, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            Versus(card, page.Stats);
        }

        /// <summary>"▲ 2,3 × lo normal" en verde, "▼" en rojo o la nota del primer video (la flecha va escrita: nunca solo el color).</summary>
        private static void Versus(RectTransform parent, MiTuboStatsView stats)
        {
            if (stats.Better == null)
            {
                // Sin nada con qué comparar (o igual que siempre) es una nota, no una marca.
                Muted(parent, stats.VersusNormal);
                return;
            }

            RectTransform row = Row(parent, "Contra lo normal", 0);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Color back = stats.Better == true ? Theme.MiTuboGood : Theme.MiTuboBad;
            Color ink = stats.Better == true ? Theme.MiTuboGoodInk : Theme.MiTuboBadInk;
            Pieces.MomentTag(row, stats.VersusNormal, back, ink);
        }

        /// <summary>
        /// Los avisos apilados, el más nuevo arriba: la meta en amarillo con su timbre, tu jefatura en
        /// rojo con ▲, y los de tu gente con su cara (los que no habías visto, en negrita con NUEVO).
        /// </summary>
        private static void News(Frame frame, MiTuboVideoPageView page)
        {
            LifePresenter presenter = frame.Presenter;
            if (page.News.Count == 0)
            {
                return;
            }

            Kicker(frame.Body, presenter.Text("ui.mitubo.tv.avisos"));
            foreach (MiTuboVideoNewsView news in page.News.Take(NewsShown))
            {
                if (news.IsGoal)
                {
                    RectTransform goal = Card(frame.Body, "Meta", Theme.MiTuboMineInk, Theme.MiTuboMine, 24);
                    RectTransform goalRow = Row(goal, "Fila", 18);
                    HorizontalLayoutGroup goalLayout = goalRow.GetComponent<HorizontalLayoutGroup>();
                    goalLayout.childForceExpandWidth = false;
                    goalLayout.childAlignment = TextAnchor.MiddleLeft;
                    Pieces.EmojiIcon(goalRow, "⭐", 64f);
                    RectTransform goalText = UiFactory.Column(goalRow, "Texto", 0, 6);
                    goalText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    RectTransform stamp = Pieces.MomentTag(goalText, presenter.Text("ui.mitubo.tv.meta"), Theme.MiTuboMineInk, Theme.MiTuboMine);
                    UiFactory.Label(goalText, news.Text, TextSize.Emphasis, Theme.MiTuboMineInk, FontStyles.Bold);
                    if (news.IsNew)
                    {
                        Moves.StampHit(stamp);
                    }

                    continue;
                }

                RectTransform box = news.IsHot ? Card(frame.Body, "Aviso", Theme.MiTuboBadInk, Theme.MiTuboBad, 20) : Card(frame.Body, "Aviso", Theme.MiTuboSoft, Theme.MiTuboCard, 20);
                RectTransform row = Row(box, "Fila", 18);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                if (news.Figure != null)
                {
                    Avatar(frame, row, news.Figure, news.Text, 78f);
                }
                else
                {
                    Pieces.EmojiIcon(row, news.Icon.Length > 0 ? news.Icon : "💬", 60f);
                }

                RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Color ink = news.IsHot ? Theme.MiTuboBadInk : Theme.MiTuboInk;
                UiFactory.Label(text, (news.IsHot ? "▲ " : string.Empty) + news.Text, TextSize.Body, ink, news.IsNew ? FontStyles.Bold : FontStyles.Normal);
                Muted(text, news.When);
                if (news.IsNew)
                {
                    Pieces.MomentTag(row, presenter.Text("ui.mitubo.tv.nuevo"), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
                }
            }

            if (page.News.Count > NewsShown)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.tv.mas_avisos", page.News.Count - NewsShown));
            }
        }

        /// <summary>
        /// Si nadie lo vio: la cara de "nadie", por qué pasa y lo que puedes hacer en un toque:
        /// mandarlo por Mensajito a tu gente (sus caras) o cambiar la miniatura (una vez).
        /// </summary>
        private static void Nobody(Frame frame, MiTuboVideoPageView page, HomeMemberView me, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = Card(frame.Body, "Nadie lo vio", Theme.MiTuboSoft, Theme.MiTuboBack, 26);
            RectTransform top = Row(card, "Arriba", 18);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.EmojiIcon(top, "😶", 72f);
            RectTransform words = UiFactory.Column(top, "Texto", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, presenter.Text("ui.mitubo.tv.nadie"), TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            Muted(words, presenter.Text("ui.mitubo.tv.nadie_nota"));

            RectTransform actions = UiFactory.Column(card, "Qué hacer", 0, 10);
            if (page.ShareTo.Count > 0)
            {
                Stretch(Pill(actions, "mitubo.compartir", presenter.Text("ui.mitubo.tv.compartir"), _videoPanel == "compartir", () =>
                {
                    _videoPanel = _videoPanel == "compartir" ? string.Empty : "compartir";
                    frame.Open(Page.MyVideo, key);
                }).transform);
            }

            if (page.CanChangeThumbnail)
            {
                Stretch(Pill(actions, "mitubo.crear", presenter.Text("ui.mitubo.tv.miniatura"), _videoPanel == "miniatura", () =>
                {
                    _videoPanel = _videoPanel == "miniatura" ? string.Empty : "miniatura";
                    frame.Open(Page.MyVideo, key);
                }).transform);
            }

            if (_answer.Length > 0)
            {
                UiFactory.Label(card, _answer, TextSize.Note, Theme.MiTuboGoodInk, FontStyles.Bold);
                _answer = string.Empty;
            }

            if (_videoPanel == "compartir")
            {
                ShareOwn(frame, card, page, key);
            }
            else if (_videoPanel == "miniatura")
            {
                ThumbnailChoices(frame, card, page, me, key);
            }
        }

        /// <summary>Tu gente en pastillas con su cara: al tocar a alguien le llega tu video por Mensajito.</summary>
        private static void ShareOwn(Frame frame, RectTransform card, MiTuboVideoPageView page, string key)
        {
            LifePresenter presenter = frame.Presenter;
            Kicker(card, presenter.Text("ui.mitubo.mandar_a"));
            RectTransform row = Pieces.SideRow(card, TapHeight, 12);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            foreach (MiTuboContactView contact in page.ShareTo)
            {
                int id = contact.Id;
                string name = contact.Name;
                Outlined(row, name, contact.Figure != null ? frame.Photo(contact.Figure) : null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 18, true, () =>
                {
                    presenter.ShareOwnMiTubo(page.Index, id);
                    _answer = "✓ " + presenter.Text("ui.mitubo.se_lo_mandaste", name);
                    frame.Changed();
                    frame.Open(Page.MyVideo, key);
                });
            }

            Moves.FadeIn(row.gameObject);
        }

        /// <summary>Las tres miniaturas posibles (con tu pieza en 3D), la que tienes marcada; tocar otra la cambia.</summary>
        private static void ThumbnailChoices(Frame frame, RectTransform card, MiTuboVideoPageView page, HomeMemberView me, string key)
        {
            LifePresenter presenter = frame.Presenter;
            Muted(card, presenter.Text("ui.mitubo.tv.miniatura_nota"));
            for (int style = 0; style < MistakesLife.Core.Devices.MiTuboStudioRules.ThumbnailStyles; style++)
            {
                int chosen = style;
                bool now = page.Card.Thumbnail == style;
                RectTransform box = Box(card, Theme.MiTuboCard, now ? Theme.MiTuboAccent : Theme.MiTuboSoft);
                RectTransform row = Row(box, "Fila", 20);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                OwnThumb(frame, row, page.Card.CategoryId, me, page.Card.With, style, page.Card.BigText, page.Card.Title, SmallThumb, SmallThumb * 16f / 9f);
                RectTransform text = UiFactory.Column(row, "Texto", 0, 4);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(text, (now ? "✓ " : string.Empty) + presenter.Text("ui.mitubo.mini." + style), TextSize.Body, Theme.MiTuboInk, now ? FontStyles.Bold : FontStyles.Normal);
                Muted(text, presenter.Text("ui.mitubo.mini.nota." + style));
                if (!now)
                {
                    TapWhole(box, () =>
                    {
                        presenter.ChangeMiTuboThumbnail(page.Index, chosen, page.Card.BigText);
                        _videoPanel = string.Empty;
                        _answer = "✓ " + presenter.Text("ui.mitubo.tv.miniatura_lista");
                        Sounds.Play(Sound.PencilTap);
                        frame.Changed();
                        frame.Open(Page.MyVideo, key);
                    });
                }
            }
        }

        // ─── Comentarios ───

        /// <summary>Los filtros (Todos, Tu gente, Por revisar) y los comentarios: lo fijado arriba, lo por revisar después.</summary>
        private static void OwnComments(Frame frame, MiTuboVideoPageView page, string key)
        {
            LifePresenter presenter = frame.Presenter;
            if (page.Closed.Length > 0)
            {
                Muted(frame.Body, page.Closed);
                return;
            }

            RectTransform filters = Pieces.SideRow(frame.Body, TapHeight, 12);
            filters.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            CommentFilterPill(frame, filters, FilterAll, presenter.Text("ui.mitubo.tv.todos"), key);
            CommentFilterPill(frame, filters, FilterPeople, presenter.Text("ui.mitubo.tv.tu_gente", page.PeopleCount), key);
            CommentFilterPill(frame, filters, FilterReview, presenter.Text("ui.mitubo.tv.por_revisar", page.ReviewCount), key);

            List<MiTuboOwnCommentView> shown = page.CommentList
                .Where(c => _commentFilter == FilterAll || (_commentFilter == FilterPeople ? c.Kind == "gente" : c.ToReview))
                .ToList();
            if (shown.Count == 0)
            {
                Muted(frame.Body, presenter.Text(_commentFilter == FilterReview ? "ui.mitubo.tv.nada_revisar" : "ui.mitubo.tv.sin_comentarios"));
            }

            foreach (MiTuboOwnCommentView comment in shown)
            {
                OwnComment(frame, page, comment, key);
            }

            int quiet = page.Comments - page.CommentList.Count;
            if (quiet > 0)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.mas_comentarios", quiet)).alignment = TextAlignmentOptions.Top;
            }
        }

        private static void CommentFilterPill(Frame frame, RectTransform row, string id, string text, string key)
        {
            Pill(row, null, text, _commentFilter == id, () =>
            {
                _commentFilter = id;
                frame.Open(Page.MyVideo, key);
            });
        }

        /// <summary>
        /// Un comentario: la cara (o la inicial), quién y cuándo, FIJADO o PROPAGANDA si toca, el
        /// texto (lo feo con ▲), los me gusta, tu respuesta con su raya, y Corazón, Fijar y
        /// Responder (o Revisar, en rojo, si es feo o propaganda).
        /// </summary>
        private static void OwnComment(Frame frame, MiTuboVideoPageView page, MiTuboOwnCommentView comment, string key)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = Row(frame.Body, "Comentario", 18);
            HorizontalLayoutGroup layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            if (comment.ToReview)
            {
                Image back = UiFactory.RoundedImage(card.gameObject, Theme.MiTuboBad);
                back.pixelsPerUnitMultiplier = 28f / 26f;
                back.raycastTarget = false;
                layout.padding = new RectOffset(16, 16, 16, 16);
            }

            if (comment.Icon.Length > 0)
            {
                Pieces.IconTile(card, comment.Icon, 78f, Theme.MiTuboSoft);
            }
            else
            {
                Avatar(frame, card, comment.Figure, comment.Author.TrimStart('@'), 78f);
            }

            RectTransform text = UiFactory.Column(card, "Texto", 0, 6);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            RectTransform who = Row(text, "Quién", 10);
            HorizontalLayoutGroup whoLayout = who.GetComponent<HorizontalLayoutGroup>();
            whoLayout.childForceExpandWidth = false;
            whoLayout.childAlignment = TextAnchor.MiddleLeft;
            string author = comment.Relation.Length > 0 ? comment.Author + " (" + comment.Relation + ")" : comment.Author;
            TextMeshProUGUI name = UiFactory.Label(who, author, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
            name.overflowMode = TextOverflowModes.Ellipsis;
            UiFactory.Label(who, "· " + comment.When, TextSize.Note, Theme.MiTuboMuted);
            if (comment.Pinned)
            {
                Pieces.MomentTag(text, presenter.Text("ui.mitubo.tv.fijado"), Theme.MiTuboInk, Theme.MiTuboBack);
            }

            if (comment.Kind == "spam")
            {
                Pieces.MomentTag(text, presenter.Text("ui.mitubo.tv.propaganda"), Theme.MiTuboBadInk, Theme.MiTuboBad);
            }

            bool rude = comment.Kind == "feo";
            UiFactory.Label(text, (rude ? "▲ " : string.Empty) + comment.Text, TextSize.Body, rude || comment.Kind == "spam" ? Theme.MiTuboBadInk : Theme.MiTuboInk);
            if (comment.Likes > 0)
            {
                RectTransform likes = Row(text, "Me gusta", 8);
                HorizontalLayoutGroup likesLayout = likes.GetComponent<HorizontalLayoutGroup>();
                likesLayout.childForceExpandWidth = false;
                likesLayout.childAlignment = TextAnchor.MiddleLeft;
                Icons.Place(likes, "mitubo.megusta", 34f, Theme.MiTuboMuted);
                UiFactory.Label(likes, comment.Likes.ToString("N0", Culture), TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono);
            }

            if (comment.Reply.Length > 0)
            {
                RectTransform reply = Row(text, "Tu respuesta", 14);
                HorizontalLayoutGroup replyLayout = reply.GetComponent<HorizontalLayoutGroup>();
                replyLayout.childForceExpandWidth = false;
                replyLayout.childForceExpandHeight = true;
                replyLayout.padding = new RectOffset(0, 0, 6, 0);
                RectTransform bar = UiFactory.Child(reply, "Raya");
                bar.gameObject.AddComponent<Image>().color = Theme.MiTuboAccent;
                LayoutElement barSize = bar.gameObject.AddComponent<LayoutElement>();
                barSize.minWidth = barSize.preferredWidth = 5f;
                RectTransform words = UiFactory.Column(reply, "Palabras", 0, 2);
                words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(words, presenter.Text("ui.mitubo.tv.tu"), TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
                UiFactory.Label(words, comment.Reply, TextSize.Body, Theme.MiTuboInk);
            }

            RectTransform actions = Row(text, "Acciones", 10);
            actions.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            int at = comment.Index;
            if (!comment.ToReview)
            {
                Pill(actions, null, comment.Hearted ? "✓ " + presenter.Text("ui.mitubo.tv.corazon") : presenter.Text("ui.mitubo.tv.corazon"), comment.Hearted, () =>
                {
                    presenter.HeartMiTuboComment(page.Index, at);
                    Sounds.Play(Sound.PencilTap);
                    frame.Changed();
                    frame.Open(Page.MyVideo, key);
                });
                Pill(actions, null, presenter.Text(comment.Pinned ? "ui.mitubo.tv.soltar" : "ui.mitubo.tv.fijar"), comment.Pinned, () =>
                {
                    presenter.PinMiTuboComment(page.Index, at);
                    frame.Open(Page.MyVideo, key);
                });
            }

            if (comment.Options.Count > 0)
            {
                string label = presenter.Text(comment.ToReview ? "ui.mitubo.tv.revisar" : "ui.mitubo.tv.responder");
                Outlined(actions, label, null, comment.ToReview ? Theme.MiTuboBadInk : Theme.MiTuboAccent, comment.ToReview ? Theme.MiTuboBadInk : Theme.MiTuboCard,
                    comment.ToReview ? Theme.MiTuboBad : Theme.MiTuboAccent, Border, 40f, 26, true, () =>
                    {
                        _cardComment = at;
                        _cardChoice = string.Empty;
                        frame.Open(Page.MyVideo, key);
                    });
            }

            Space(frame.Body, 6f);
        }

        /// <summary>
        /// La carta al centro para responder o revisar un comentario: fondo oscurecido y bloqueado,
        /// el logo y el comentario con su cara arriba, las opciones en cajas con lo bueno y lo malo
        /// (la que conviene con su franja de color, sin decirlo con palabras), el dado (marca una al
        /// azar; eliges tú) y Confirmar o Volver.
        /// </summary>
        private static void OpenCommentCard(Frame frame, MiTuboVideoPageView page, MiTuboOwnCommentView comment, string key)
        {
            LifePresenter presenter = frame.Presenter;
            DecisionCard(
                frame,
                presenter.Text(comment.ToReview ? "ui.mitubo.tv.carta_revisar" : "ui.mitubo.tv.carta_responder"),
                saidRow =>
                {
                    if (comment.Icon.Length > 0)
                    {
                        Pieces.IconTile(saidRow, comment.Icon, 88f, Theme.MiTuboSoft);
                    }
                    else
                    {
                        Avatar(frame, saidRow, comment.Figure, comment.Author.TrimStart('@'), 88f);
                    }
                },
                comment.Relation.Length > 0 ? comment.Author + " (" + comment.Relation + ")" : comment.Author,
                comment.Text,
                comment.ToReview,
                comment.Options,
                () => _cardComment = -1,
                choice =>
                {
                    presenter.ModerateMiTuboComment(page.Index, comment.Index, choice);
                    _cardComment = -1;
                    frame.Changed();
                    frame.Open(Page.MyVideo, key);
                });
        }

        /// <summary>
        /// La carta de decisión de MiTubo (comentarios y directo): fondo oscurecido y bloqueado, el
        /// logo, quién dijo qué con su cara, las opciones en cajas con lo bueno y lo malo (la que
        /// conviene con su franja, sin palabras), el dado (marca una; confirmas tú) y Confirmar. Con
        /// <paramref name="back"/> en null no se puede dejar para después.
        /// </summary>
        private static void DecisionCard(Frame frame, string kicker, System.Action<RectTransform> face, string author, string said, bool bad,
            IReadOnlyList<MiTuboReplyOptionView> options, System.Action? back, System.Action<string> confirm)
        {
            LifePresenter presenter = frame.Presenter;
            void Again() => DecisionCard(frame, kicker, face, author, said, bad, options, back, confirm);
            CloseCard();
            Canvas? canvas = frame.Body.GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.rootCanvas.transform : frame.Body.root;
            _shade = UiFactory.Overlay(root, "MiTubo · carta", Theme.MomentShade);
            VerticalLayoutGroup shadeLayout = _shade.gameObject.AddComponent<VerticalLayoutGroup>();
            shadeLayout.childControlWidth = true;
            shadeLayout.childControlHeight = true;
            shadeLayout.childForceExpandWidth = true;
            shadeLayout.childForceExpandHeight = true;
            RectTransform body = UiFactory.ScrollColumn(_shade, "Carta", 48, 22);
            ((RectTransform)body.parent!.parent!).GetComponent<Image>().color = Color.clear;
            body.GetComponent<VerticalLayoutGroup>().padding.top = 160;

            RectTransform card = Card(body, "Carta", Theme.MiTuboAccent, Theme.MiTuboCard, 32);
            card.GetComponent<VerticalLayoutGroup>().spacing = 16;
            RectTransform top = Row(card, "Arriba", 12);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.AppLogo(top, "mitubo", 64f);
            Kicker(top, kicker);

            RectTransform saidBox = Box(card, Theme.MiTuboBack, bad ? Theme.MiTuboBadInk : Theme.MiTuboSoft);
            RectTransform saidRow = Row(saidBox, "Quién", 16);
            HorizontalLayoutGroup saidLayout = saidRow.GetComponent<HorizontalLayoutGroup>();
            saidLayout.childForceExpandWidth = false;
            saidLayout.childAlignment = TextAnchor.UpperLeft;
            face(saidRow);
            RectTransform saidText = UiFactory.Column(saidRow, "Texto", 0, 4);
            saidText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(saidText, author, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(saidText, "“" + said + "”", TextSize.Emphasis, bad ? Theme.MiTuboBadInk : Theme.MiTuboInk);

            UiFactory.Label(card, presenter.Text("ui.mitubo.tv.que_haces"), TextSize.Title, Theme.MiTuboInk, FontStyles.Normal, Face.Title);
            foreach (MiTuboReplyOptionView option in options)
            {
                bool chosen = option.Id == _cardChoice;
                RectTransform box = Box(card, Theme.MiTuboCard, chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft, option.Recommended ? Theme.MiTuboAccent : (Color?)null);
                RectTransform head = Row(box, "Cabeza", 14);
                HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
                headLayout.childForceExpandWidth = false;
                headLayout.childAlignment = TextAnchor.MiddleLeft;
                Pieces.EmojiIcon(head, option.Icon, 52f);
                UiFactory.Label(head, (chosen ? "✓ " : string.Empty) + option.Label, TextSize.Emphasis, Theme.MiTuboInk, chosen ? FontStyles.Bold : FontStyles.Normal);
                Pieces.MomentChips(box, new[] { option.Good }, new[] { option.Bad });
                string id = option.Id;
                TapWhole(box, () =>
                {
                    _cardChoice = id;
                    Sounds.Play(Sound.PencilTap);
                    Again();
                });
            }

            Pieces.DiceButton(card, presenter.Text("ui.mitubo.al_azar"), () =>
            {
                // El dado marca una opción al azar: confirmas tú.
                List<MiTuboReplyOptionView> others = options.Where(o => o.Id != _cardChoice).ToList();
                _cardChoice = others[Random.Range(0, others.Count)].Id;
                Again();
            }, Theme.MiTuboInk);

            RectTransform buttons = Row(card, "Botones", 22);
            if (back != null)
            {
                Stretch(Outlined(buttons, presenter.Text("ui.mitubo.tv.volver"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, () =>
                {
                    back();
                    CloseCard();
                }).transform);
            }

            bool ready = _cardChoice.Length > 0;
            Outlined(buttons, presenter.Text("ui.mitubo.tv.confirmar"), null, ready ? Theme.MiTuboAccent : Theme.MiTuboSoft, ready ? Theme.MiTuboAccent : Theme.MiTuboBack,
                ready ? Theme.MiTuboAccentInk : Theme.MiTuboMuted, Border, 40f, 30, true, () =>
                {
                    if (_cardChoice.Length == 0)
                    {
                        return;
                    }

                    string choice = _cardChoice;
                    _cardChoice = string.Empty;
                    Sounds.Play(Sound.Approved);
                    CloseCard();
                    confirm(choice);
                }).GetComponent<LayoutElement>().flexibleWidth = 1;
            Stretch(buttons.GetChild(buttons.childCount - 1));
            Moves.FadeIn(card.parent.gameObject, 0.25f);
        }

        /// <summary>Un botón a todo el ancho que le toca, con cuerpo: todos los botones grandes de MiTubo miden lo mismo.</summary>
        private static void Stretch(Transform button)
        {
            button.GetComponent<LayoutElement>().flexibleWidth = 1;
            Transform edge = button.GetChild(0);
            edge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            edge.GetChild(0).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            HorizontalLayoutGroup inside = edge.GetChild(0).GetComponent<HorizontalLayoutGroup>();
            inside.childAlignment = TextAnchor.MiddleCenter;
            // Más alto por dentro: un botón ancho y bajo se ve flaco.
            inside.padding.top = inside.padding.bottom = 24;
            button.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = true;
        }

        /// <summary>Que los cuadros de una fila tengan el mismo ancho.</summary>
        private static void EqualTiles(RectTransform row)
        {
            foreach (Transform tile in row)
            {
                LayoutElement size = tile.GetComponent<LayoutElement>();
                if (size == null)
                {
                    size = tile.gameObject.AddComponent<LayoutElement>();
                }

                size.preferredWidth = 0;
                size.flexibleWidth = 1;
            }
        }

        // ─── Estadísticas ───

        /// <summary>
        /// Las estadísticas, fáciles de leer como en el boceto: cuatro cuadros (vistas contra lo
        /// normal, horas para las 4.000, suscriptores que llegaron y se fueron, lo que ganó o su
        /// requisito apagado), los 100 puntos de quién entró, la curva de cuántos siguen viendo con
        /// dónde se fue más gente, de dónde llegaron, tus últimos videos y quiénes lo ven.
        /// </summary>
        private static void Stats(Frame frame, MiTuboVideoPageView page, string key)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboStatsView stats = page.Stats;
            RectTransform first = Row(frame.Body, "Cuadros", 18);
            Tile(first, presenter.Text("ui.mitubo.tv.vistas"), stats.Views, stats.VersusNormal);
            Tile(first, presenter.Text("ui.mitubo.tv.horas"), stats.Hours, stats.HoursGoal);
            RectTransform second = Row(frame.Body, "Cuadros", 18);
            Tile(second, presenter.Text("ui.mitubo.tv.suscriptores"), stats.SubscribersGained, stats.SubscribersLost.Length > 0 ? stats.SubscribersLost : presenter.Text("ui.mitubo.tv.nadie_se_fue"));
            RectTransform earned = Card(second, "Ganó", stats.EarnedLocked ? Theme.MiTuboSoft : Theme.MiTuboGoodInk, stats.EarnedLocked ? Theme.MiTuboBack : Theme.MiTuboGood, 26);
            Kicker(earned, presenter.Text("ui.mitubo.tv.gano"));
            RectTransform earnedRow = Row(earned, "Fila", 10);
            earnedRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            if (stats.EarnedLocked)
            {
                Icons.Place(earnedRow, "mitubo.candado", 52f, Theme.MiTuboMuted);
            }

            UiFactory.Label(earnedRow, stats.EarnedLocked ? "—" : "US$", TextSize.Amount, stats.EarnedLocked ? Theme.MiTuboMuted : Theme.MiTuboGoodInk, FontStyles.Bold, Face.Mono);
            Muted(earned, stats.Earned);
            EqualTiles(first);
            EqualTiles(second);

            // De cada 100 a las que se lo mostró la app, cuántas entraron: 100 puntos, los que entraron en color.
            RectTransform clicks = Card(frame.Body, "Clics", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(clicks, presenter.Text("ui.mitubo.tv.de_cada_100"));
            Dots(clicks, stats.ClickDots);
            UiFactory.Label(clicks, stats.ClickText, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            if (page.CanChangeThumbnail)
            {
                Pill(clicks, "mitubo.crear", presenter.Text("ui.mitubo.tv.miniatura"), false, () =>
                {
                    _videoTab = TabComments;
                    _videoPanel = "miniatura";
                    frame.Open(Page.MyVideo, key);
                });
            }

            // La curva de cuántos siguen viendo, en barras del principio al final; la caída más grande en color.
            RectTransform keep = Card(frame.Body, "Se quedan", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            if (_scrollWanted == "curva")
            {
                _scrollTarget = (RectTransform)keep.parent;
            }

            Kicker(keep, presenter.Text("ui.mitubo.tv.siguen_viendo"));
            RectTransform curve = Row(keep, "Curva", 6);
            HorizontalLayoutGroup curveLayout = curve.GetComponent<HorizontalLayoutGroup>();
            curveLayout.childAlignment = TextAnchor.LowerCenter;
            curveLayout.childForceExpandWidth = true;
            for (int i = 0; i < stats.Curve.Count; i++)
            {
                VerticalBar(curve, (float)stats.Curve[i], i == stats.DropAt ? Theme.MiTuboAccent : Theme.MiTuboSoft, 200f, i == stats.DropAt);
            }

            RectTransform ends = Row(keep, "Extremos", 0);
            UiFactory.Label(ends, presenter.Text("ui.mitubo.tv.inicio"), TextSize.Note, Theme.MiTuboMuted);
            UiFactory.Label(ends, presenter.Text("ui.mitubo.tv.final"), TextSize.Note, Theme.MiTuboMuted).alignment = TextAlignmentOptions.Right;
            UiFactory.Label(keep, stats.KeepText, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            Muted(keep, "▼ " + stats.DropText);

            RectTransform from = Card(frame.Body, "De dónde", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(from, presenter.Text("ui.mitubo.tv.de_donde"));
            foreach (MiTuboShareView source in stats.Sources)
            {
                Bar(from, source.Label, source.Percent);
            }

            if (stats.Last.Count > 1)
            {
                RectTransform last = Card(frame.Body, "Tus últimos", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
                Kicker(last, presenter.Text("ui.mitubo.tv.ultimos", stats.Last.Count));
                RectTransform bars = Row(last, "Barras", 10);
                HorizontalLayoutGroup barsLayout = bars.GetComponent<HorizontalLayoutGroup>();
                barsLayout.childAlignment = TextAnchor.LowerCenter;
                float most = Mathf.Max(1, stats.Last.Max());
                for (int i = 0; i < stats.Last.Count; i++)
                {
                    Color color = i == stats.LastBest ? Theme.MiTuboMineInk : i == stats.LastCurrent ? Theme.MiTuboAccent : Theme.MiTuboSoft;
                    VerticalBar(bars, stats.Last[i] / most, color, 160f, i == stats.LastCurrent);
                }

                Muted(last, presenter.Text("ui.mitubo.tv.ultimos_nota"));
            }

            RectTransform ages = Card(frame.Body, "Edades", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(ages, presenter.Text("ui.mitubo.tv.quienes"));
            foreach (MiTuboShareView age in stats.Ages)
            {
                Bar(ages, presenter.Text("ui.mitubo.tv.anos", age.Label), age.Percent);
            }

            Muted(frame.Body, stats.Note);
        }

        /// <summary>Diez filas de diez puntos: los que entraron en el color de la app, el resto apagado.</summary>
        private static void Dots(RectTransform parent, int filled)
        {
            RectTransform grid = UiFactory.Child(parent, "Puntos");
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(30f, 30f);
            layout.spacing = new Vector2(14f, 12f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 10;
            layout.childAlignment = TextAnchor.MiddleCenter;
            grid.gameObject.AddComponent<LayoutElement>().preferredHeight = (10 * 30f) + (9 * 12f);
            for (int i = 0; i < 100; i++)
            {
                RectTransform dot = UiFactory.Child(grid, "Punto");
                Image disc = dot.gameObject.AddComponent<Image>();
                disc.sprite = Icons.Get(Icons.Disc);
                disc.color = i < filled ? Theme.MiTuboAccent : Theme.MiTuboSoft;
                disc.raycastTarget = false;
            }
        }

        /// <summary>Una barra parada (alto según la parte), con borde si es la que se mira.</summary>
        private static void VerticalBar(RectTransform row, float share, Color color, float height, bool marked)
        {
            RectTransform slot = UiFactory.Child(row, "Barra");
            LayoutElement size = slot.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            size.flexibleWidth = 1;
            RectTransform bar = UiFactory.Child(slot, "Relleno");
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, Mathf.Clamp(share, 0.03f, 1f));
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            Image fill = UiFactory.RoundedImage(bar.gameObject, color);
            fill.pixelsPerUnitMultiplier = 28f / 8f;
            fill.raycastTarget = false;
            if (marked)
            {
                Outline line = bar.gameObject.AddComponent<Outline>();
                line.effectColor = Theme.MiTuboInk;
                line.effectDistance = new Vector2(3f, -3f);
            }
        }
    }
}
