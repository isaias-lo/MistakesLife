#nullable enable
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// MiTubo parte 2 (boceto v3 aprobado por Isaias el 11-12-2026, "2. Crear"): tu canal en la
    /// pestaña Tú y el estudio para grabar en 5 pasos (categoría, la carta de idea, cómo lo haces,
    /// la miniatura y el título), con el paquete Creador de contenido. La carta de idea va al
    /// centro, con los colores de MiTubo, y se desliza (✕ Otra / ✓ Esta) o se elige al azar con el
    /// dado (regla de cartas del 12-12-2026). Las opciones van en cajas con lo que cambian.
    /// </summary>
    public static partial class MiTuboScreen
    {
        /// <summary>Lo que el jugador va eligiendo en el estudio.</summary>
        private static MiTuboDraft _draft = new MiTuboDraft();

        /// <summary>En qué paso va (1 a 5; 6 es ¡Subido!).</summary>
        private static int _step = 1;

        /// <summary>Qué carta de idea se está mirando.</summary>
        private static int _ideaIndex;

        /// <summary>Lo que pasó al publicar (para ¡Subido!), o null.</summary>
        private static MiTuboPublishedView? _published;

        /// <summary>Por qué no se pudo publicar (se muestra una vez).</summary>
        private static string _refusal = string.Empty;

        /// <summary>Alto de la miniatura chica (las tres de elegir, tus videos).</summary>
        private const float SmallThumb = 196f;

        /// <summary>Empieza un video nuevo desde el paso 1.</summary>
        public static void StartStudio()
        {
            _draft = new MiTuboDraft();
            _step = 1;
            _ideaIndex = 0;
            _published = null;
            _refusal = string.Empty;
        }

        /// <summary>Para las capturas: deja el estudio en un paso con lo elegido hasta ahí.</summary>
        public static void StudioForCapture(int step, MiTuboDraft draft, MiTuboPublishedView? published = null)
        {
            _step = step;
            _draft = draft;
            _ideaIndex = 0;
            _published = published;
            _refusal = string.Empty;
        }

        // ─── Tu canal (pestaña Tú) ───

        /// <summary>
        /// Arriba de Tú, con el paquete: si no tienes canal, la tarjeta para abrirlo (tres nombres
        /// con tu nombre); si lo tienes, su cabecera (tu cara, el nombre, los suscriptores), las
        /// dos metas del programa de socios con sus barras, tu racha, Grabar, tus videos y lo que
        /// ya descubriste o falta por descubrir.
        /// </summary>
        private static void DrawChannel(Frame frame, MiTuboChannelView channel)
        {
            LifePresenter presenter = frame.Presenter;
            if (!channel.HasChannel)
            {
                DrawOpenChannel(frame, channel);
                return;
            }

            RectTransform head = Row(frame.Body, "Canal", 26);
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.childForceExpandWidth = false;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            Avatar(frame, head, channel.Me, channel.Name, 150f);
            RectTransform name = UiFactory.Column(head, "Nombre", 0, 2);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(name, channel.Name, TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Bold);
            UiFactory.Label(name, channel.Subscribers + " · " + presenter.Text("ui.mitubo.n_videos", channel.Videos.Count), TextSize.Note, Theme.MiTuboMuted);
            Muted(name, channel.Since);
            if (_scrollWanted == "arriba")
            {
                _scrollTarget = head;
            }

            if (channel.Videos.Count == 0)
            {
                // Canal nuevo: lo primero que se ve es qué grabar (con tus temas), no metas en cero.
                FirstVideo(frame);
            }

            // Las dos metas del programa de socios (1.000 suscriptores y 4.000 horas en 12 meses), con su barra.
            RectTransform goals = Card(frame.Body, "Socios", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(goals, presenter.Text("ui.mitubo.socios"));
            Goal(goals, presenter.Text("ui.mitubo.socios_subs", channel.SubscriberCount.ToString("N0", Culture)), channel.SubscriberCount / (float)MiTuboStudioRules.ProgramSubscribers);
            Goal(goals, presenter.Text("ui.mitubo.socios_horas", channel.Hours.ToString("N0", Culture)), channel.Hours / (float)MiTuboStudioRules.ProgramHours);
            Muted(goals, presenter.Text("ui.mitubo.socios_nota"));

            RectTransform streak = Row(frame.Body, "Racha", 14);
            HorizontalLayoutGroup streakLayout = streak.GetComponent<HorizontalLayoutGroup>();
            streakLayout.childForceExpandWidth = false;
            streakLayout.childAlignment = TextAnchor.MiddleLeft;
            Icons.Place(streak, "mitubo.listo", 44f, Theme.MiTuboMineInk);
            UiFactory.Label(streak, channel.Streak, TextSize.Body, Theme.MiTuboMineInk, FontStyles.Bold);

            Big(frame.Body, "mitubo.crear", presenter.Text("ui.mitubo.grabar"), () =>
            {
                StartStudio();
                frame.Open(Page.Studio, string.Empty);
            });
            Muted(frame.Body, presenter.Text("ui.mitubo.te_quedan", channel.FreeTime));
            LiveEntry(frame);

            Kicker(frame.Body, presenter.Text("ui.mitubo.tus_videos"));

            foreach (MiTuboOwnCardView video in channel.Videos.Take(6))
            {
                OwnRow(frame, video, channel.Me);
            }

            Found(frame, channel.Found);
            Space(frame.Body, 20f);
        }

        /// <summary>
        /// Canal nuevo sin videos (revisión crítica del 15-12: no dejarlo vacío): los temas que
        /// sabes o te salen natural, cada uno con por qué; tocar uno va directo a sus cartas de idea.
        /// </summary>
        private static void FirstVideo(Frame frame)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboStudioView? studio = presenter.MiTuboStudio();
            RectTransform card = Card(frame.Body, "Primer video", Theme.MiTuboAccent, Theme.MiTuboCard, 26);
            Kicker(card, presenter.Text("ui.mitubo.tv.primer"));
            Muted(card, presenter.Text("ui.mitubo.sin_videos_propios"));
            if (studio == null)
            {
                return;
            }

            foreach (MiTuboCategoryOptionView category in studio.Categories.Where(c => c.Open).Take(3))
            {
                RectTransform box = Box(card, Theme.MiTuboBack, Theme.MiTuboSoft);
                RectTransform row = Row(box, "Tema", 16);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                Pieces.IconTile(row, category.Icon, 72f, Theme.MiTuboThumb(category.Id));
                RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(text, category.Name, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
                Muted(text, category.Why);
                UiFactory.Label(row, "›", TextSize.Title, Theme.MiTuboAccent, FontStyles.Bold);
                string id = category.Id;
                TapWhole(box, () =>
                {
                    StartStudio();
                    _draft.CategoryId = id;
                    _step = 2;
                    frame.Open(Page.Studio, string.Empty);
                });
            }

            Muted(card, presenter.Text("ui.mitubo.tv.primer_nota"));
        }

        /// <summary>Abrir tu canal: el logo, elegir uno de los tres nombres y Abrir.</summary>
        private static void DrawOpenChannel(Frame frame, MiTuboChannelView channel)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = Card(frame.Body, "Abrir canal", Theme.MiTuboAccent, Theme.MiTuboCard, 30);
            card.GetComponent<VerticalLayoutGroup>().spacing = 14;
            RectTransform top = Row(card, "Arriba", 18);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.AppLogo(top, "mitubo", 96f);
            UiFactory.Label(top, presenter.Text("ui.mitubo.abrir_canal"), TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Normal, Face.Title);
            if (channel.Blocked.Length > 0)
            {
                Muted(card, channel.Blocked);
                return;
            }

            Muted(card, presenter.Text("ui.mitubo.abrir_canal_nota"));
            for (int i = 0; i < channel.Names.Count; i++)
            {
                int index = i;
                RectTransform box = Box(card, Theme.MiTuboBack, i == _nameChoice ? Theme.MiTuboAccent : Theme.MiTuboSoft);
                TapWhole(box, () =>
                {
                    _nameChoice = index;
                    frame.Open(Page.Profile, string.Empty);
                });
                UiFactory.Label(box, channel.Names[i].Name, TextSize.Emphasis, Theme.MiTuboInk, i == _nameChoice ? FontStyles.Bold : FontStyles.Normal);
            }

            Big(card, "mitubo.listo", presenter.Text("ui.mitubo.abrir"), () =>
            {
                if (presenter.OpenMiTuboChannel(_nameChoice))
                {
                    _nameChoice = 0;
                    _scrollGoal = "arriba";
                    frame.Changed();
                }

                frame.Open(Page.Profile, string.Empty);
            });
            Moves.FadeIn(card.gameObject);
        }

        /// <summary>Qué nombre está elegido al abrir el canal.</summary>
        private static int _nameChoice;

        /// <summary>Una meta con su texto y su barra (el número va escrito: la barra nunca sola).</summary>
        private static void Goal(RectTransform parent, string text, float share)
        {
            UiFactory.Label(parent, text, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold, Face.Mono);
            RectTransform track = UiFactory.Child(parent, "Barra");
            Image back = UiFactory.RoundedImage(track.gameObject, Theme.MiTuboSoft);
            back.pixelsPerUnitMultiplier = 28f / 11f;
            back.raycastTarget = false;
            LayoutElement size = track.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 22f;
            RectTransform fill = UiFactory.Child(track, "Relleno");
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp(share, 0.02f, 1f), 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Image fillImage = UiFactory.RoundedImage(fill.gameObject, Theme.MiTuboAccent);
            fillImage.pixelsPerUnitMultiplier = 28f / 11f;
            fillImage.raycastTarget = false;
        }

        /// <summary>Un video tuyo en la lista: su miniatura chica, el título y sus cifras (o PROGRAMADO).</summary>
        private static void OwnRow(Frame frame, MiTuboOwnCardView video, HomeMemberView me)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform row = Row(frame.Body, "Tu video", 20);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            RectTransform thumb = OwnThumb(frame, row, video.CategoryId, me, video.With, video.Thumbnail, video.BigText, video.Title, SmallThumb, SmallThumb * 16f / 9f);
            if (video.Scheduled)
            {
                Corner(thumb, presenter.Text("ui.mitubo.programado"), new Vector2(0f, 0f), new Vector2(10f, 10f), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
            }
            else if (video.Star)
            {
                // La combinación que te funcionó: su marca escrita en la miniatura (la letra no tiene estrella).
                Corner(thumb, presenter.Text("ui.mitubo.combinacion_corta"), new Vector2(0f, 0f), new Vector2(10f, 10f), Theme.MiTuboMine, Theme.MiTuboMineInk);
            }

            RectTransform text = UiFactory.Column(row, "Texto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI title = UiFactory.Label(text, video.Title, TextSize.Note, Theme.MiTuboInk, FontStyles.Bold);
            title.maxVisibleLines = 2;
            title.overflowMode = TextOverflowModes.Ellipsis;
            UiFactory.Label(text, video.Scheduled ? video.When : video.Views + " · " + video.When, TextSize.Note, Theme.MiTuboMuted);
            if (!video.Scheduled)
            {
                UiFactory.Label(text, presenter.Text("ui.mitubo.cifras", video.Likes.ToString("N0", Culture), video.Comments.ToString("N0", Culture)), TextSize.Note, Theme.MiTuboMuted);
            }

            if (video.NewNews > 0)
            {
                // Lo nuevo de este video (comentarios, quién lo compartió, metas): se ve en la fila y al abrirlo.
                Pieces.MomentTag(text, presenter.Text(video.NewNews == 1 ? "ui.mitubo.tv.un_aviso" : "ui.mitubo.tv.n_avisos", video.NewNews), Theme.MiTuboAccent, Theme.MiTuboAccentInk);
            }

            // Toda la fila abre tu video (después de subir: avisos, comentarios y estadísticas).
            int index = video.Index;
            TapWhole(row, () => OpenMyVideo(frame, index));
            Space(frame.Body, 6f);
        }

        /// <summary>Lo que ya descubriste (con ✓) y lo que falta por descubrir (con candado y cómo se abre).</summary>
        private static void Found(Frame frame, IReadOnlyList<MiTuboFoundView> found)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform card = Card(frame.Body, "Por descubrir", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(card, presenter.Text("ui.mitubo.por_descubrir"));
            foreach (MiTuboFoundView item in found.OrderBy(f => f.Done))
            {
                RectTransform row = Row(card, item.Name, 16);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.UpperLeft;
                Icons.Place(row, item.Done ? "mitubo.listo" : "mitubo.candado", 44f, item.Done ? Theme.MiTuboGoodInk : Theme.MiTuboMuted);
                RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(text, item.Name, TextSize.Body, item.Done ? Theme.MiTuboInk : Theme.MiTuboMuted, FontStyles.Bold);
                Muted(text, item.Done ? item.What : item.How + " · " + item.What);
            }
        }

        // ─── El estudio en 5 pasos ───

        /// <summary>Dibuja el paso en que va el estudio.</summary>
        private static void DrawStudio(Frame frame)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboStudioView? studio = presenter.MiTuboStudio(_draft.CategoryId.Length > 0 ? _draft.CategoryId : null, _draft.IdeaId.Length > 0 ? _draft.IdeaId : null);
            if (studio == null)
            {
                frame.Open(Page.Profile, string.Empty);
                return;
            }

            if (_step >= 6 && _published != null)
            {
                DrawUploaded(frame, _published, studio);
                return;
            }

            StepHead(frame, studio);
            switch (_step)
            {
                case 1:
                    StepCategory(frame, studio);
                    break;
                case 2:
                    StepIdea(frame, studio);
                    break;
                case 3:
                    StepHow(frame, studio);
                    break;
                case 4:
                    StepThumbnail(frame, studio);
                    break;
                default:
                    StepTitle(frame, studio);
                    break;
            }

            Space(frame.Body, 30f);
        }

        /// <summary>Arriba de cada paso: "Paso 2 de 5", cinco rayas (las hechas de color) y el nombre del paso.</summary>
        private static void StepHead(Frame frame, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform top = Row(frame.Body, "Paso", 14);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            if (_step > 1)
            {
                Pill(top, null, "‹ " + presenter.Text("ui.mitubo.atras"), false, () =>
                {
                    _step--;
                    _refusal = string.Empty;
                    frame.Open(Page.Studio, string.Empty);
                });
            }

            RectTransform fill = UiFactory.Child(top, "Hueco");
            fill.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(top, presenter.Text("ui.mitubo.paso", _step), TextSize.Note, Theme.MiTuboMuted, FontStyles.Bold, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform bars = Row(frame.Body, "Rayas", 10);
            for (int i = 1; i <= 5; i++)
            {
                RectTransform bar = UiFactory.Child(bars, "Raya");
                Image image = UiFactory.RoundedImage(bar.gameObject, i <= _step ? Theme.MiTuboAccent : Theme.MiTuboSoft);
                image.pixelsPerUnitMultiplier = 28f / 5f;
                image.raycastTarget = false;
                LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = 10f;
                size.flexibleWidth = 1;
            }

            string[] names = { "categoria", "idea", "como", "miniatura", "titulo" };
            UiFactory.Label(frame.Body, presenter.Text("ui.mitubo.paso." + names[Mathf.Clamp(_step, 1, 5) - 1]), TextSize.Title, Theme.MiTuboInk, FontStyles.Normal, Face.Title);
        }

        /// <summary>
        /// Paso 1, como el boceto: las categorías de a dos, cada una con su ícono, por qué te sale,
        /// y sus medidores de "Se busca" y "Competencia" (con el número escrito). Las cerradas van
        /// con candado y cómo se abren.
        /// </summary>
        private static void StepCategory(Frame frame, MiTuboStudioView studio)
        {
            // Lo que cuesta, antes de tocar (revisión crítica del 15-12).
            Muted(frame.Body, frame.Presenter.Text("ui.mitubo.costo_grabar", studio.FreeTime));
            RectTransform row = null!;
            for (int i = 0; i < studio.Categories.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = Row(frame.Body, "Fila", 18);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                }

                CategoryTile(frame, row, studio.Categories[i]);
            }

            if (studio.Categories.Count % 2 == 1)
            {
                    LayoutElement gap = UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>();
                gap.preferredWidth = 0f;
                gap.flexibleWidth = 1;
            }
        }

        private static void CategoryTile(Frame frame, RectTransform row, MiTuboCategoryOptionView category)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform tile = Card(row, category.Name, category.Open ? Theme.MiTuboSoft : Theme.MiTuboBack, category.Open ? Theme.MiTuboCard : Theme.MiTuboBack, 22);
            LayoutElement tileSize = tile.parent.gameObject.AddComponent<LayoutElement>();
            tileSize.minWidth = 0f;
            tileSize.preferredWidth = 0f;
            tileSize.flexibleWidth = 1;
            tile.GetComponent<VerticalLayoutGroup>().spacing = 8;
            RectTransform top = Row(tile, "Arriba", 12);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.EmojiIcon(top, category.Icon, 56f);
            if (!category.Open)
            {
                Icons.Place(top, "mitubo.candado", 40f, Theme.MiTuboMuted);
            }

            UiFactory.Label(tile, category.Name, TextSize.Body, category.Open ? Theme.MiTuboInk : Theme.MiTuboMuted, FontStyles.Bold);
            Muted(tile, category.Open ? category.Why : category.LockText);
            if (category.Open)
            {
                Meter(tile, presenter.Text("ui.mitubo.se_busca"), category.Demand, Theme.MiTuboGoodInk);
                Meter(tile, presenter.Text("ui.mitubo.competencia"), category.Competition, Theme.MiTuboBadInk);
                string id = category.Id;
                TapWhole((RectTransform)tile.parent, () =>
                {
                    if (_draft.CategoryId != id)
                    {
                        _draft = new MiTuboDraft { CategoryId = id };
                        _ideaIndex = 0;
                    }

                    _step = 2;
                    frame.Open(Page.Studio, string.Empty);
                });
            }
        }

        /// <summary>Un medidor de 1 a 5: su nombre arriba y abajo cinco rayitas (las prendidas de color) con el número escrito.</summary>
        private static void Meter(RectTransform parent, string name, int value, Color color)
        {
            Muted(parent, name);
            RectTransform row = Row(parent, name, 8);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            for (int i = 1; i <= 5; i++)
            {
                RectTransform dot = UiFactory.Child(row, "Punto");
                LayoutElement size = dot.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 24f;
                size.minHeight = size.preferredHeight = 16f;
                Image image = UiFactory.RoundedImage(dot.gameObject, i <= value ? color : Theme.MiTuboSoft);
                image.pixelsPerUnitMultiplier = 28f / 4f;
                image.raycastTarget = false;
            }

            UiFactory.Label(row, value + "/5", TextSize.Note, Theme.MiTuboMuted, FontStyles.Normal, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// Paso 2: la carta de idea al centro, con los colores de MiTubo: arriba la categoría y
        /// "1 de 3", la cara de quien sale (o la tuya), la idea en grande, qué grabas y sus timbres
        /// (✓ lo bueno, ! lo que ojo, ★ combinación, ✕ el riesgo: la marca va escrita). Se desliza
        /// a la izquierda (Otra) o a la derecha (Esta); abajo, los dos botones y el dado.
        /// </summary>
        private static void StepIdea(Frame frame, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            if (studio.Ideas.Count == 0)
            {
                Muted(frame.Body, presenter.Text("ui.mitubo.sin_videos"));
                return;
            }

            _ideaIndex = ((_ideaIndex % studio.Ideas.Count) + studio.Ideas.Count) % studio.Ideas.Count;
            MiTuboIdeaCardView idea = studio.Ideas[_ideaIndex];
            MiTuboCategoryOptionView? category = studio.Categories.FirstOrDefault(c => c.Id == _draft.CategoryId);

            RectTransform holder = UiFactory.Column(frame.Body, "Mesa", 26, 0);
            holder.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            RectTransform card = Card(holder, "Carta", Theme.MiTuboAccent, Theme.MiTuboCard, 34);
            card.GetComponent<VerticalLayoutGroup>().spacing = 16;
            card.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            RectTransform top = Row(card, "Arriba", 12);
            HorizontalLayoutGroup topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.childForceExpandWidth = false;
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            Pieces.AppLogo(top, "mitubo", 64f);
            if (category != null)
            {
                Pieces.EmojiIcon(top, category.Icon, 40f);
            }

            Kicker(top, category?.Name ?? string.Empty);
            UiFactory.Child(top, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Pieces.MomentTag(top, presenter.Text("ui.mitubo.de", _ideaIndex + 1, studio.Ideas.Count), Theme.MiTuboSoft, Theme.MiTuboInk);

            RectTransform faceRow = Row(card, "Cara", 0);
            faceRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            faceRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Avatar(frame, faceRow, idea.With?.Figure ?? studio.Me, idea.With?.Name ?? string.Empty, 170f);

            TextMeshProUGUI title = UiFactory.Label(card, idea.Title, TextSize.Title, Theme.MiTuboInk, FontStyles.Normal, Face.Title);
            title.alignment = TextAlignmentOptions.Top;
            TextMeshProUGUI detail = UiFactory.Label(card, idea.Detail, TextSize.Body, Theme.MiTuboMuted);
            detail.alignment = TextAlignmentOptions.Top;
            foreach (MiTuboTagView tag in idea.Tags)
            {
                IdeaTag(card, tag);
            }

            // La carta se toma con el dedo: su borde recibe el arrastre.
            card.parent.GetComponent<Image>().raycastTarget = true;
            CardSwipe swipe = card.parent.gameObject.AddComponent<CardSwipe>();
            swipe.Chosen = side =>
            {
                if (side == 1)
                {
                    TakeIdea(frame, idea);
                    return;
                }

                _ideaIndex++;
                frame.Open(Page.Studio, string.Empty);
            };
            Moves.FadeIn(card.parent.gameObject);

            RectTransform buttons = Row(frame.Body, "Botones", 22);
            Stretch(Outlined(buttons, "‹  " + presenter.Text("ui.mitubo.otra"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, () =>
            {
                _ideaIndex++;
                frame.Open(Page.Studio, string.Empty);
            }).transform);
            Stretch(Outlined(buttons, presenter.Text("ui.mitubo.esta") + "  ›", null, Theme.MiTuboAccent, Theme.MiTuboAccent, Theme.MiTuboAccentInk, Border, 40f, 30, true,
                () => TakeIdea(frame, idea)).transform);
            // Publicar ya (revisión crítica del 15-12: menos toques hasta vivirlo): la idea con lo
            // recomendado (largo, de cerca, con gancho) en un toque; los pasos 3 a 5 quedan para quien quiere elegir.
            Stretch(Outlined(frame.Body, presenter.Text("ui.mitubo.publicar_ya"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, () =>
            {
                _draft.IdeaId = idea.Id;
                _draft.WithId = idea.With?.Id;
                _draft.Form = MiTuboStudioRules.FormLong;
                _draft.Thumbnail = 1;
                _draft.Title = 1;
                Publish(frame, presenter);
            }, "mitubo.crear").transform);
            Muted(frame.Body, presenter.Text("ui.mitubo.publicar_ya.nota", studio.FreeTime));

            Pieces.DiceButton(frame.Body, presenter.Text("ui.mitubo.al_azar"), () =>
            {
                // El dado muestra otra carta al azar: nunca elige por ti.
                _ideaIndex += 1 + Random.Range(0, Mathf.Max(1, studio.Ideas.Count - 1));
                frame.Open(Page.Studio, string.Empty);
            }, Theme.MiTuboInk);
        }

        private static void TakeIdea(Frame frame, MiTuboIdeaCardView idea)
        {
            _draft.IdeaId = idea.Id;
            _draft.WithId = idea.With?.Id;
            _step = 3;
            frame.Open(Page.Studio, string.Empty);
        }

        /// <summary>Un timbre de la carta: la marca escrita (✓, !, ★, ✕) y su texto, con su color.</summary>
        private static void IdeaTag(RectTransform card, MiTuboTagView tag)
        {
            string mark = tag.Kind == "bueno" ? "✓" : tag.Kind == "estrella" ? "+" : tag.Kind == "malo" ? "×" : "!";
            Color back = tag.Kind == "bueno" ? Theme.MiTuboGood : tag.Kind == "estrella" ? Theme.MiTuboMine : tag.Kind == "malo" ? Theme.MiTuboBad : Theme.MiTuboSoft;
            Color ink = tag.Kind == "bueno" ? Theme.MiTuboGoodInk : tag.Kind == "estrella" ? Theme.MiTuboMineInk : tag.Kind == "malo" ? Theme.MiTuboBadInk : Theme.MiTuboInk;
            RectTransform row = Row(card, "Timbre", 0);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Pieces.MomentTag(row, mark + " " + tag.Text, back, ink);
        }

        /// <summary>
        /// Paso 3: el largo en cajas (corto, largo, serie; las que no has descubierto, con candado
        /// y cómo se abren) y ¿con quién?, con las caras de tu gente (quien no quiere salir, tachado).
        /// </summary>
        private static void StepHow(Frame frame, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            // El set en 3D (revisión crítica del 15-12): tu pieza del tema con quien sale contigo; cambia al elegir.
            Kicker(frame.Body, presenter.Text("ui.mitubo.tv.en_el_set"));
            HomeMemberView? companion = studio.Companions.FirstOrDefault(c => c.Id == _draft.WithId)?.Figure;
            OwnThumb(frame, frame.Body, _draft.CategoryId, studio.Me, companion, 0, false, string.Empty, WideHeight * 0.62f, null);
            foreach (MiTuboChoiceView form in studio.Forms)
            {
                bool chosen = _draft.Form == form.Id;
                RectTransform box = Box(frame.Body, form.Open ? Theme.MiTuboCard : Theme.MiTuboBack, chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft,
                    form.Id == MiTuboStudioRules.FormLong ? Theme.MiTuboAccent : (Color?)null);
                RectTransform head = Row(box, "Cabeza", 12);
                HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
                headLayout.childForceExpandWidth = false;
                headLayout.childAlignment = TextAnchor.MiddleLeft;
                Icons.Place(head, form.Open ? (chosen ? "mitubo.listo" : "mitubo.cortos") : "mitubo.candado", 44f, chosen ? Theme.MiTuboAccent : Theme.MiTuboMuted);
                UiFactory.Label(head, form.Name, TextSize.Emphasis, form.Open ? Theme.MiTuboInk : Theme.MiTuboMuted, chosen ? FontStyles.Bold : FontStyles.Normal);
                Muted(box, form.Note);
                if (form.Open)
                {
                    string id = form.Id;
                    TapWhole(box, () =>
                    {
                        _draft.Form = id;
                        frame.Open(Page.Studio, string.Empty);
                    });
                }
            }

            Kicker(frame.Body, presenter.Text("ui.mitubo.con_quien"));
            RectTransform people = Pieces.SideRow(frame.Body, TapHeight, 14);
            MiTuboIdeaCardView? idea = studio.Ideas.FirstOrDefault(i => i.Id == _draft.IdeaId);
            if (idea?.With == null)
            {
                Pill(people, null, presenter.Text("ui.mitubo.solo"), !_draft.WithId.HasValue, () =>
                {
                    _draft.WithId = null;
                    frame.Open(Page.Studio, string.Empty);
                });
            }

            foreach (MiTuboCompanionView person in studio.Companions)
            {
                bool on = _draft.WithId == person.Id;
                int id = person.Id;
                string text = person.WillAppear ? person.Name : "× " + person.Name + " · " + presenter.Text("ui.mitubo.tag.no_quiere");
                Outlined(people, text, person.Figure == null ? null : frame.Photo(person.Figure), on ? Theme.MiTuboInk : Theme.MiTuboSoft, on ? Theme.MiTuboInk : Theme.MiTuboCard,
                    on ? Theme.MiTuboBack : person.WillAppear ? Theme.MiTuboInk : Theme.MiTuboMuted, Border, 40f, 26, on, () =>
                    {
                        if (!person.WillAppear)
                        {
                            return;
                        }

                        _draft.WithId = id;
                        frame.Open(Page.Studio, string.Empty);
                    });
            }

            Next(frame, 4);
        }

        /// <summary>
        /// Paso 4: las tres miniaturas hechas con tu pieza en 3D y tu cara (plano medio, de cerca
        /// sonriendo, cara exagerada), cada una con lo que cambia, y Letras grandes.
        /// </summary>
        private static void StepThumbnail(Frame frame, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboIdeaCardView? idea = studio.Ideas.FirstOrDefault(i => i.Id == _draft.IdeaId);
            HomeMemberView? with = studio.Companions.FirstOrDefault(c => c.Id == _draft.WithId)?.Figure;
            string bigText = studio.Titles.Count > 0 ? studio.Titles[1].Name : idea?.Title ?? string.Empty;
            foreach (MiTuboChoiceView choice in studio.Thumbnails)
            {
                int style = int.Parse(choice.Id, Culture);
                bool chosen = _draft.Thumbnail == style;
                RectTransform box = Box(frame.Body, Theme.MiTuboCard, chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft);
                RectTransform row = Row(box, "Fila", 20);
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.childForceExpandWidth = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                OwnThumb(frame, row, _draft.CategoryId, studio.Me, with, style, _draft.BigText, bigText, SmallThumb, SmallThumb * 16f / 9f);
                RectTransform text = UiFactory.Column(row, "Texto", 0, 4);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(text, (chosen ? "✓ " : string.Empty) + choice.Name, TextSize.Body, Theme.MiTuboInk, chosen ? FontStyles.Bold : FontStyles.Normal);
                Muted(text, choice.Note);
                TapWhole(box, () =>
                {
                    _draft.Thumbnail = style;
                    frame.Open(Page.Studio, string.Empty);
                });
            }

            Toggle(frame, presenter.Text("ui.mitubo.letras"), string.Empty, _draft.BigText, true, on => _draft.BigText = on);
            Next(frame, 5);
        }

        /// <summary>
        /// Paso 5: los tres títulos de tu idea en cajas (honesto, con gancho, clickbait) con lo que
        /// cambia cada uno (el de gancho con la franja: equilibrado), los interruptores (anuncios
        /// desde los 18, comentarios, esperar a fin de mes), el dado y Publicar.
        /// </summary>
        private static void StepTitle(Frame frame, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            // Así se verá en Para ti (revisión crítica del 15-12): tu miniatura en 3D con el título elegido debajo.
            Kicker(frame.Body, presenter.Text("ui.mitubo.tv.asi_se_vera"));
            HomeMemberView? with = studio.Companions.FirstOrDefault(c => c.Id == _draft.WithId)?.Figure;
            string chosenTitle = _draft.Title < studio.Titles.Count ? studio.Titles[_draft.Title].Name : string.Empty;
            OwnThumb(frame, frame.Body, _draft.CategoryId, studio.Me, with, _draft.Thumbnail, _draft.BigText, chosenTitle, WideHeight * 0.62f, null);
            UiFactory.Label(frame.Body, chosenTitle, TextSize.Body, Theme.MiTuboInk, FontStyles.Bold);
            string[][] gains = { new[] { "se_quedan" }, new[] { "mas_clics" }, new[] { "muchos_clics" } };
            string[][] losses = { new[] { "menos_clics" }, new[] { "algunos_se_van" }, new[] { "se_van", "comentan_feo" } };
            foreach (MiTuboChoiceView choice in studio.Titles)
            {
                int style = int.Parse(choice.Id, Culture);
                bool chosen = _draft.Title == style;
                RectTransform box = Box(frame.Body, Theme.MiTuboCard, chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft, style == 1 ? Theme.MiTuboAccent : (Color?)null);
                Pieces.MomentTag(box, presenter.Text("ui.mitubo.titulo." + style).ToUpperInvariant(), chosen ? Theme.MiTuboAccent : Theme.MiTuboSoft, chosen ? Theme.MiTuboAccentInk : Theme.MiTuboInk);
                UiFactory.Label(box, "“" + choice.Name + "”", TextSize.Emphasis, Theme.MiTuboInk, chosen ? FontStyles.Bold : FontStyles.Normal);
                if (chosen)
                {
                    Pieces.MomentChips(box, gains[style].Select(k => presenter.Text("ui.mitubo.cambia." + k)), losses[style].Select(k => presenter.Text("ui.mitubo.cambia." + k)));
                }

                TapWhole(box, () =>
                {
                    _draft.Title = style;
                    frame.Open(Page.Studio, string.Empty);
                });
            }

            Pieces.DiceButton(frame.Body, presenter.Text("ui.mitubo.al_azar"), () =>
            {
                _draft.Title = (_draft.Title + 1 + Random.Range(0, MiTuboStudioRules.TitleStyles - 1)) % MiTuboStudioRules.TitleStyles;
                frame.Open(Page.Studio, string.Empty);
            }, Theme.MiTuboInk);

            Toggle(frame, presenter.Text("ui.mitubo.anuncios"), studio.AdsNote, _draft.Ads && studio.AdsAllowed, studio.AdsAllowed, on => _draft.Ads = on);
            Toggle(frame, presenter.Text("ui.mitubo.comentarios_abiertos"), string.Empty, _draft.CommentsOpen, true, on => _draft.CommentsOpen = on);
            Toggle(frame, presenter.Text("ui.mitubo.esperar_fin_mes"), presenter.Text("ui.mitubo.esperar_fin_mes.nota"), _draft.WaitMonthEnd, true, on => _draft.WaitMonthEnd = on);

            if (_refusal.Length > 0)
            {
                RectTransform bad = Card(frame.Body, "No se pudo", Theme.MiTuboBadInk, Theme.MiTuboBad, 22);
                UiFactory.Label(bad, "× " + _refusal, TextSize.Body, Theme.MiTuboBadInk, FontStyles.Bold);
            }

            MiTuboChoiceView? form = studio.Forms.FirstOrDefault(f => f.Id == _draft.Form);
            Big(frame.Body, "mitubo.crear", presenter.Text("ui.mitubo.publicar"), () => Publish(frame, presenter));
            if (form != null)
            {
                Muted(frame.Body, form.Note + " · " + presenter.Text("ui.mitubo.te_quedan", studio.FreeTime));
            }
        }

        /// <summary>Publica el borrador: ¡Subido!, o vuelve al paso 5 con por qué no se pudo.</summary>
        private static void Publish(Frame frame, LifePresenter presenter)
        {
            MiTuboPublishedView published = presenter.PublishMiTubo(_draft);
            if (!published.Done)
            {
                _refusal = published.Refusal;
                _step = 5;
                frame.Open(Page.Studio, string.Empty);
                return;
            }

            _published = published;
            _step = 6;
            Sounds.Play(Sound.Approved);
            frame.Changed();
            frame.Open(Page.Studio, string.Empty);
        }

        /// <summary>
        /// ¡Subido!: tu miniatura con el timbre SUBIDO, el título, lo que esperas (un número grande
        /// con su nota: depende de la suerte), tu racha y lo que descubriste.
        /// </summary>
        private static void DrawUploaded(Frame frame, MiTuboPublishedView published, MiTuboStudioView studio)
        {
            LifePresenter presenter = frame.Presenter;
            MiTuboOwnCardView video = published.Video!;
            RectTransform thumb = OwnThumb(frame, frame.Body, _draft.CategoryId, studio.Me, video.With, video.Thumbnail, video.BigText, video.Title, WideHeight, null);
            RectTransform stamp = Pieces.Stamp(thumb, presenter.Text("ui.mitubo.subido"), new Vector2(1f, 0f), new Vector2(-30f, 30f), Theme.MiTuboAccent, Theme.MiTuboCard, Face.Mono);
            Moves.StampHit(stamp);
            if (!video.BigText)
            {
                // Con letras grandes el título ya se lee en la miniatura: no se repite abajo.
                UiFactory.Label(frame.Body, video.Title, TextSize.Emphasis, Theme.MiTuboInk, FontStyles.Bold);
            }

            if (published.When.Length > 0)
            {
                Pieces.MomentTag(frame.Body, presenter.Text("ui.mitubo.programado") + " · " + published.When, Theme.MiTuboAccent, Theme.MiTuboAccentInk);
            }

            RectTransform expect = Card(frame.Body, "Lo que esperas", Theme.MiTuboSoft, Theme.MiTuboCard, 26);
            Kicker(expect, presenter.Text("ui.mitubo.lo_que_esperas"));
            UiFactory.Label(expect, published.Expected, TextSize.Subtitle, Theme.MiTuboInk, FontStyles.Bold);
            Muted(expect, presenter.Text("ui.mitubo.esperas_nota"));

            RectTransform streak = Row(frame.Body, "Racha", 14);
            HorizontalLayoutGroup streakLayout = streak.GetComponent<HorizontalLayoutGroup>();
            streakLayout.childForceExpandWidth = false;
            streakLayout.childAlignment = TextAnchor.MiddleLeft;
            Icons.Place(streak, "mitubo.listo", 44f, Theme.MiTuboMineInk);
            UiFactory.Label(streak, published.Streak, TextSize.Body, Theme.MiTuboMineInk, FontStyles.Bold);

            foreach (MiTuboFoundView found in published.Found)
            {
                RectTransform banner = Card(frame.Body, "Descubriste", Theme.MiTuboMineInk, Theme.MiTuboMine, 24);
                UiFactory.Label(banner, presenter.Text("ui.mitubo.descubriste") + " " + found.Name, TextSize.Emphasis, Theme.MiTuboMineInk, FontStyles.Bold);
                UiFactory.Label(banner, found.What, TextSize.Note, Theme.MiTuboMineInk);
                Moves.FadeIn(banner.parent.gameObject, 0.35f, 0.6f);
            }

            Big(frame.Body, "mitubo.listo", presenter.Text("ui.mitubo.tv.ver_como_va") + "  ›", () =>
            {
                StartStudio();
                OpenMyVideo(frame, video.Index);
            });
            Stretch(Outlined(frame.Body, presenter.Text("ui.mitubo.listo"), null, Theme.MiTuboSoft, Theme.MiTuboCard, Theme.MiTuboInk, Border, 40f, 30, true, () =>
            {
                StartStudio();
                frame.Open(Page.Profile, string.Empty);
            }).transform);
            Space(frame.Body, 30f);
        }

        // ─── Piezas del estudio ───

        /// <summary>
        /// La miniatura de tu video: tu pieza en 3D del tema y encima tú (y quien sale contigo), más
        /// cerca según la miniatura (0 plano medio, 1 de cerca, 2 cara exagerada, un poco girada) y,
        /// con Letras grandes, el título corto encima.
        /// </summary>
        private static RectTransform OwnThumb(Frame frame, RectTransform parent, string categoryId, HomeMemberView me, HomeMemberView? with, int style, bool bigText, string text,
            float height, float? width)
        {
            RectTransform thumb = UiFactory.Child(parent, "Miniatura");
            LayoutElement size = thumb.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            if (width.HasValue)
            {
                size.minWidth = size.preferredWidth = width.Value;
                size.flexibleWidth = 0;
            }

            Image back = UiFactory.RoundedImage(thumb.gameObject, Theme.MiTuboThumb(categoryId));
            back.pixelsPerUnitMultiplier = 28f / 22f;
            back.raycastTarget = false;
            thumb.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            Texture2D? room = Resources.Load<Texture2D>("MiTubo/fondo." + categoryId.Substring(categoryId.LastIndexOf('.') + 1));
            if (room != null)
            {
                RectTransform place = UiFactory.Child(thumb, "Pieza");
                UiFactory.Stretch(place);
                RawImage picture = place.gameObject.AddComponent<RawImage>();
                picture.texture = room;
                picture.raycastTarget = false;
            }

            // Con letras grandes, la gente se corre a la derecha y las letras van a la izquierda: nunca sobre una cara.
            bool words = bigText && text.Length > 0;
            // Se mide según el ancho, para que sirva igual en la lista y en la foto grande; de a dos, la cámara se acerca menos.
            bool pair = words && with != null;
            float center = !words ? 0.5f : pair ? 0.71f : 0.72f;
            float zoom = style == 2 ? (pair ? 1.25f : 1.55f) : style == 1 ? (pair ? 1.15f : 1.3f) : 1.04f;
            float tall = height * zoom;
            float wide = tall * CutoutWidth / CutoutHeight;
            Person(frame, thumb, me, tall, wide, center, with == null ? 0f : -wide * 0.28f, style == 2 ? 6f : 0f, style >= 1 ? -height * (zoom - 1f) * 0.6f : 0f);
            if (with != null)
            {
                Person(frame, thumb, with, tall * 0.96f, wide * 0.96f, center, wide * 0.32f, style == 2 ? -4f : 0f, style >= 1 ? -height * (zoom - 1f) * 0.6f : 0f);
            }

            if (words)
            {
                RectTransform panel = UiFactory.Child(thumb, "Letras");
                panel.anchorMin = new Vector2(0f, 0.28f);
                panel.anchorMax = new Vector2(pair ? 0.42f : 0.47f, 1f);
                panel.offsetMin = new Vector2(height * 0.05f, 0f);
                panel.offsetMax = new Vector2(0f, -height * 0.05f);
                Color shade = Theme.MiTuboBadge;
                Image panelImage = UiFactory.RoundedImage(panel.gameObject, new Color(shade.r, shade.g, shade.b, 0.78f));
                panelImage.pixelsPerUnitMultiplier = 28f / 14f;
                panelImage.raycastTarget = false;
                TextMeshProUGUI label = UiFactory.Label(panel, text.ToUpperInvariant(), height > 300f ? TextSize.Title : TextSize.Note, Theme.MiTuboShadeInk, FontStyles.Bold, Face.Title);
                UiFactory.Stretch(label.rectTransform);
                float inset = height * 0.05f;
                label.rectTransform.offsetMin = new Vector2(inset, inset);
                label.rectTransform.offsetMax = new Vector2(-inset, -inset);
                label.enableAutoSizing = true;
                label.fontSizeMin = 14;
                label.fontSizeMax = height > 300f ? TextSize.Title : TextSize.Note;
                label.alignment = TextAlignmentOptions.Left;
            }

            return thumb;
        }

        private static void Person(Frame frame, RectTransform thumb, HomeMemberView figure, float tall, float wide, float center, float x, float turn, float y)
        {
            RectTransform person = UiFactory.Child(thumb, "Persona");
            person.anchorMin = person.anchorMax = new Vector2(center, 0f);
            person.pivot = new Vector2(0.5f, 0f);
            person.sizeDelta = new Vector2(wide, tall);
            person.anchoredPosition = new Vector2(x, y);
            person.localEulerAngles = new Vector3(0f, 0f, turn);
            RawImage cutout = person.gameObject.AddComponent<RawImage>();
            cutout.texture = frame.Cutout(figure);
            cutout.raycastTarget = false;
        }

        /// <summary>Un interruptor en su fila: el nombre, su nota y Sí/No escrito (nunca solo el color).</summary>
        private static void Toggle(Frame frame, string name, string note, bool on, bool enabled, System.Action<bool> set, Page page = Page.Studio)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform row = Row(frame.Body, name, 16);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            RectTransform text = UiFactory.Column(row, "Texto", 0, 2);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(text, name, TextSize.Body, enabled ? Theme.MiTuboInk : Theme.MiTuboMuted, FontStyles.Bold);
            if (note.Length > 0)
            {
                Muted(text, note);
            }

            Outlined(row, on ? "✓ " + presenter.Text("ui.mitubo.si") : presenter.Text("ui.mitubo.no"), null, on ? Theme.MiTuboAccent : Theme.MiTuboSoft, on ? Theme.MiTuboAccent : Theme.MiTuboCard,
                on ? Theme.MiTuboAccentInk : enabled ? Theme.MiTuboInk : Theme.MiTuboMuted, Border, 40f, 26, true, () =>
                {
                    if (!enabled)
                    {
                        return;
                    }

                    set(!on);
                    frame.Open(page, string.Empty);
                });
        }

        /// <summary>Seguir al paso siguiente.</summary>
        private static void Next(Frame frame, int step)
        {
            Big(frame.Body, "mitubo.listo", frame.Presenter.Text("ui.mitubo.siguiente"), () =>
            {
                _step = step;
                frame.Open(Page.Studio, string.Empty);
            });
        }

        /// <summary>El botón grande de MiTubo (Grabar, Seguir, Publicar): relleno del color de la app, con ícono.</summary>
        private static void Big(RectTransform parent, string icon, string text, UnityAction onClick)
        {
            Button big = Outlined(parent, text, null, Theme.MiTuboAccent, Theme.MiTuboAccent, Theme.MiTuboAccentInk, Border, 40f, 34, true, onClick, icon);
            Stretch(big.transform);
        }

        /// <summary>
        /// Una caja de MiTubo para elegir: con las mismas esquinas redondas de sus tarjetas, el borde
        /// del color de la app si está elegida y, si conviene, una franja a la izquierda (sin palabras).
        /// </summary>
        private static RectTransform Box(RectTransform parent, Color fill, Color border, Color? stripe = null)
        {
            RectTransform box = Card(parent, "Caja", border, fill, 24);
            if (stripe.HasValue)
            {
                box.GetComponent<VerticalLayoutGroup>().padding.left = 46;
                RectTransform band = UiFactory.Child(box, "Franja");
                band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                band.anchorMin = new Vector2(0f, 0f);
                band.anchorMax = new Vector2(0f, 1f);
                band.pivot = new Vector2(0f, 0.5f);
                band.sizeDelta = new Vector2(12f, -40f);
                band.anchoredPosition = new Vector2(18f, 0f);
                Image image = UiFactory.RoundedImage(band.gameObject, stripe.Value);
                image.pixelsPerUnitMultiplier = 28f / 6f;
                image.raycastTarget = false;
            }

            return box;
        }

        /// <summary>Hace que se pueda tocar una caja entera.</summary>
        private static void TapWhole(RectTransform box, UnityAction onClick)
        {
            Image? image = box.GetComponent<Image>();
            if (image == null)
            {
                image = box.gameObject.AddComponent<Image>();
                image.color = Color.clear;
            }

            image.raycastTarget = true;
            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
        }

        private static readonly System.Globalization.CultureInfo Culture = System.Globalization.CultureInfo.GetCultureInfo("es-CL");
    }
}
