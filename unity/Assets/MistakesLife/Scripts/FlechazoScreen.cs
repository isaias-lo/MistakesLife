#nullable enable

using System;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Flechazo, la app de citas del celular (bocetos aprobados el 01-12-2026, identidad A "Vino":
    /// https://claude.ai/artifact/3nXwTSPSLgocs3U3j4m5xW). Sigue el modo del juego: granate con
    /// rosado en oscuro (nunca negro) y rosado claro con vino en claro; titulares en Fraunces.
    /// Páginas: Descubrir (un perfil a la vez, con No y Me gusta), ¡Flechazo! (cuando es mutuo),
    /// Tus matches, la conversación (contestar e invitar a una cita) y A quién ves. Regla: aquí no
    /// se decide nada; se dibuja lo que da <see cref="LifePresenter.Flechazo"/> y se le pasan los toques.
    /// </summary>
    public static class FlechazoScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = FlechazoRules.AppId;

        /// <summary>Las páginas de la app.</summary>
        public enum Page
        {
            Discover,
            MatchMade,
            Matches,
            Chat,
            Settings,
        }

        /// <summary>Lo que el celular le presta a Flechazo para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, LifePresenter presenter, Action<string> prepare, Action<Page, int> open, Action changed,
                Action<int> openChat, Func<HomeMemberView, Texture> photo)
            {
                Body = body;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Changed = changed;
                OpenChat = openChat;
                Photo = photo;
            }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            public LifePresenter Presenter { get; }

            /// <summary>Limpia la pantalla y pone la barra con el título y los colores de Flechazo.</summary>
            public Action<string> Prepare { get; }

            /// <summary>Abre otra página (con el número del match, si es de un match).</summary>
            public Action<Page, int> Open { get; }

            /// <summary>Avisa a la vida que algo cambió (los globos rojos).</summary>
            public Action Changed { get; }

            /// <summary>Abre la conversación de Mensajito con esa persona.</summary>
            public Action<int> OpenChat { get; }

            /// <summary>La foto carnet de una figura (su cara del 3D).</summary>
            public Func<HomeMemberView, Texture> Photo { get; }
        }

        /// <summary>Si el último me gusta no fue mutuo (se avisa una vez arriba del perfil siguiente).</summary>
        private static bool _notMutual;

        /// <summary>Dibuja una página de Flechazo.</summary>
        public static void Draw(Frame frame, Page page, int matchIndex)
        {
            FlechazoView? view = frame.Presenter.Flechazo();
            frame.Prepare(frame.Presenter.Text(AppId));
            if (view == null)
            {
                UiFactory.Label(frame.Body, frame.Presenter.Text("ui.flechazo.sin_cuenta"), TextSize.Body, Theme.FlechazoMuted);
                return;
            }

            if (page != Page.MatchMade)
            {
                Tabs(frame, view, page);
            }

            if (view.PartnerNote.Length > 0 && page == Page.Discover)
            {
                RectTransform note = UiFactory.Column(frame.Body, "Tu pareja", 20, 0, Theme.FlechazoUnknown);
                UiFactory.Label(note, view.PartnerNote, TextSize.Note, Theme.FlechazoInk);
            }

            switch (page)
            {
                case Page.MatchMade:
                    DrawMatchMade(frame, view, matchIndex);
                    break;
                case Page.Matches:
                    DrawMatches(frame, view);
                    break;
                case Page.Chat:
                    DrawChat(frame, view, matchIndex);
                    break;
                case Page.Settings:
                    DrawSettings(frame, view);
                    break;
                default:
                    DrawDiscover(frame, view);
                    break;
            }
        }

        /// <summary>Las tres páginas arriba; la abierta va en el color de Flechazo, en negrita y con un punto (nunca solo el color).</summary>
        private static void Tabs(Frame frame, FlechazoView view, Page current)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform tabs = Row(frame.Body, "Páginas", 10);
            Tab(frame, tabs, presenter.Text("ui.flechazo.descubrir"), Page.Discover, current == Page.Discover);
            Tab(frame, tabs, presenter.Text("ui.flechazo.matches") + (view.Unseen > 0 ? " · " + view.Unseen : string.Empty), Page.Matches,
                current == Page.Matches || current == Page.Chat);
            Tab(frame, tabs, presenter.Text("ui.flechazo.ajustes"), Page.Settings, current == Page.Settings);
            Space(frame.Body, 8f);
        }

        private static void Tab(Frame frame, RectTransform row, string text, Page page, bool chosen)
        {
            Button tab = UiFactory.MakeButton(row, chosen ? "• " + text : text, chosen ? Theme.FlechazoAccent : Theme.FlechazoCard,
                chosen ? Theme.FlechazoAccentInk : Theme.FlechazoInk, () => frame.Open(page, -1), TextSize.Note, 92, 8);
            tab.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>
        /// Descubrir: un perfil a la vez, como en las apps: su foto, nombre y edad, en qué anda, su
        /// comuna, qué busca y sus gustos (los en común, marcados). Abajo, lo que todavía no sabes
        /// (en gris) y los botones No y Me gusta.
        /// </summary>
        private static void DrawDiscover(Frame frame, FlechazoView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (_notMutual)
            {
                _notMutual = false;
                UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.no_mutuo"), TextSize.Note, Theme.FlechazoMuted, FontStyles.Italic);
            }

            UiFactory.Label(frame.Body, view.LeftLabel, TextSize.Note, Theme.FlechazoMuted, FontStyles.Normal, Face.Mono);
            if (view.Profiles.Count == 0)
            {
                return;
            }

            FlechazoProfileView profile = view.Profiles[0];
            RectTransform card = UiFactory.Column(frame.Body, "Perfil", 20, 12, Theme.FlechazoCard);
            Pieces.Photo(card, frame.Photo(profile.Figure), false, 560);
            Title(card, profile.Name, TextSize.BigTitle, Theme.FlechazoInk);
            if (profile.Work.Length > 0)
            {
                UiFactory.Label(card, profile.Work, TextSize.Body, Theme.FlechazoInk);
            }

            UiFactory.Label(card, profile.Commune, TextSize.Note, Theme.FlechazoMuted);
            UiFactory.Label(card, presenter.Text("ui.flechazo.busca", profile.LookingFor), TextSize.Note, Theme.FlechazoAccent, FontStyles.Bold);

            RectTransform chips = Row(card, "Gustos", 8);
            bool anyShared = false;
            foreach (FlechazoInterestView interest in profile.Interests)
            {
                anyShared |= interest.Shared;
                RectTransform chip = UiFactory.Column(chips, "Gusto", 10, 4, interest.Shared ? Theme.FlechazoShared : Theme.FlechazoBack);
                if (interest.Icon.Length > 0)
                {
                    Pieces.EmojiIcon(chip, interest.Icon, 44f);
                }

                UiFactory.Label(chip, (interest.Shared ? "✓ " : string.Empty) + interest.Name, TextSize.Note, Theme.FlechazoInk,
                    interest.Shared ? FontStyles.Bold : FontStyles.Normal).alignment = TextAlignmentOptions.Center;
            }

            if (anyShared)
            {
                UiFactory.Label(card, "✓ " + presenter.Text("ui.flechazo.en_comun"), TextSize.Note, Theme.FlechazoMuted);
            }

            RectTransform unknown = UiFactory.Column(card, "Lo que no sabes", 16, 8, Theme.FlechazoBack);
            UiFactory.Label(unknown, presenter.Text("ui.flechazo.no_sabes"), TextSize.Note, Theme.FlechazoMuted);
            foreach (string key in new[] { "ui.flechazo.caracter", "ui.flechazo.salud", "ui.flechazo.plata" })
            {
                RectTransform line = Row(unknown, "Barra gris", 12);
                UiFactory.Label(line, presenter.Text(key) + "  ?", TextSize.Note, Theme.FlechazoMuted, FontStyles.Normal, Face.Mono);
                RectTransform bar = UiFactory.Column(line, "Gris", 0, 0, Theme.FlechazoUnknown);
                bar.gameObject.AddComponent<LayoutElement>().minHeight = 18f;
            }

            Space(frame.Body, 12f);
            RectTransform buttons = Row(frame.Body, "No y Me gusta", 16);
            int index = profile.Index;
            UiFactory.MakeButton(buttons, presenter.Text("ui.flechazo.no"), Theme.FlechazoUnknown, Theme.FlechazoInk, () =>
            {
                presenter.PassFlechazo(index);
                frame.Open(Page.Discover, -1);
            }, TextSize.Emphasis, 110, 16);
            UiFactory.MakeButton(buttons, presenter.Text("ui.flechazo.me_gusta"), Theme.FlechazoAccent, Theme.FlechazoAccentInk, () =>
            {
                if (presenter.LikeFlechazo(index))
                {
                    frame.Changed();
                    FlechazoView? after = presenter.Flechazo();
                    frame.Open(Page.MatchMade, after == null || after.Matches.Count == 0 ? -1 : after.Matches[0].Index);
                    return;
                }

                _notMutual = true;
                frame.Open(Page.Discover, -1);
            }, TextSize.Emphasis, 110, 16).GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
        }

        /// <summary>¡Flechazo!: le gustaste también. Su foto, el aviso de que se enfría y los dos botones.</summary>
        private static void DrawMatchMade(Frame frame, FlechazoView view, int matchIndex)
        {
            LifePresenter presenter = frame.Presenter;
            FlechazoMatchView? match = Find(view, matchIndex);
            if (match == null)
            {
                DrawDiscover(frame, view);
                return;
            }

            Space(frame.Body, 24f);
            Title(frame.Body, presenter.Text("ui.flechazo.match_titulo"), TextSize.Cover, Theme.FlechazoAccent).alignment = TextAlignmentOptions.Center;
            Pieces.Photo(frame.Body, frame.Photo(match.Figure), false, 480);
            UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.match_texto", FirstName(match.Name)), TextSize.Emphasis, Theme.FlechazoInk, FontStyles.Bold)
                .alignment = TextAlignmentOptions.Center;
            UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.match_nota"), TextSize.Note, Theme.FlechazoMuted).alignment = TextAlignmentOptions.Center;
            Space(frame.Body, 12f);
            int index = match.Index;
            UiFactory.MakeButton(frame.Body, presenter.Text("ui.flechazo.escribirle"), Theme.FlechazoAccent, Theme.FlechazoAccentInk, () =>
            {
                if (match.CanWrite)
                {
                    presenter.WriteFlechazo(index);
                }

                frame.Open(Page.Chat, index);
            }, TextSize.Emphasis, 110, 16);
            UiFactory.MakeButton(frame.Body, presenter.Text("ui.flechazo.seguir"), Theme.FlechazoCard, Theme.FlechazoInk, () =>
            {
                presenter.SeeFlechazo(index);
                frame.Changed();
                frame.Open(Page.Discover, -1);
            }, TextSize.Body, 96, 14);
        }

        /// <summary>Tus matches: cada uno con su foto, su nombre y en qué van; lo nuevo dice "Nuevo" (no solo un color).</summary>
        private static void DrawMatches(Frame frame, FlechazoView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (view.Matches.Count == 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.sin_matches"), TextSize.Body, Theme.FlechazoMuted);
                return;
            }

            foreach (FlechazoMatchView match in view.Matches)
            {
                RectTransform card = Row(frame.Body, "Match", 16);
                Image back = card.gameObject.AddComponent<Image>();
                back.color = match.Open ? Theme.FlechazoCard : Theme.FlechazoBack;
                HorizontalLayoutGroup cardLayout = card.GetComponent<HorizontalLayoutGroup>();
                cardLayout.padding = new RectOffset(16, 16, 16, 16);
                cardLayout.childForceExpandWidth = false;
                RectTransform photo = UiFactory.Column(card, "Foto", 0, 0);
                LayoutElement size = photo.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.minWidth = 150f;
                size.flexibleWidth = 0;
                Pieces.Photo(photo, frame.Photo(match.Figure), !match.Open, 200);

                RectTransform text = UiFactory.Column(card, "Texto", 0, 6);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Title(text, (match.IsNew ? "• " : string.Empty) + match.Name, TextSize.Emphasis, Theme.FlechazoInk);
                UiFactory.Label(text, match.Status, TextSize.Note, match.IsNew ? Theme.FlechazoAccent : Theme.FlechazoMuted, match.IsNew ? FontStyles.Bold : FontStyles.Normal);
                int index = match.Index;
                UiFactory.MakeButton(text, presenter.Text("ui.flechazo.escribirle"), Theme.FlechazoBack, Theme.FlechazoAccent, () => frame.Open(Page.Chat, index),
                    TextSize.Note, 92, 8);
                Space(frame.Body, 6f);
            }
        }

        /// <summary>
        /// La conversación con un match: las burbujas (las tuyas a la derecha, en el color de
        /// Flechazo), y abajo lo que puedes hacer: escribirle, contestar su pregunta o invitarla a una cita.
        /// </summary>
        private static void DrawChat(Frame frame, FlechazoView view, int matchIndex)
        {
            LifePresenter presenter = frame.Presenter;
            FlechazoMatchView? match = Find(view, matchIndex);
            if (match == null)
            {
                DrawMatches(frame, view);
                return;
            }

            if (match.IsNew)
            {
                presenter.SeeFlechazo(match.Index);
                frame.Changed();
            }

            RectTransform head = Row(frame.Body, "Con quién", 16);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform photo = UiFactory.Column(head, "Foto", 0, 0);
            LayoutElement size = photo.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.minWidth = 120f;
            size.flexibleWidth = 0;
            Pieces.Photo(photo, frame.Photo(match.Figure), false, 160);
            RectTransform who = UiFactory.Column(head, "Nombre", 0, 4);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Title(who, match.Name, TextSize.Title, Theme.FlechazoInk);
            UiFactory.Label(who, match.Status, TextSize.Note, Theme.FlechazoMuted);
            Space(frame.Body, 8f);

            foreach (FlechazoLineView line in match.Lines)
            {
                Bubble(frame.Body, line.Text, line.Mine);
            }

            Space(frame.Body, 12f);
            int index = match.Index;
            if (match.CanWrite)
            {
                UiFactory.MakeButton(frame.Body, presenter.Text("ui.flechazo.escribirle"), Theme.FlechazoAccent, Theme.FlechazoAccentInk, () =>
                {
                    presenter.WriteFlechazo(index);
                    frame.Open(Page.Chat, index);
                }, TextSize.Body, 96, 14);
            }

            if (match.Replies.Count > 0)
            {
                UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.que_contestas"), TextSize.Body, Theme.FlechazoInk, FontStyles.Bold);
                for (int i = 0; i < match.Replies.Count; i++)
                {
                    int reply = i;
                    UiFactory.MakeButton(frame.Body, match.Replies[i], Theme.FlechazoCard, Theme.FlechazoInk, () =>
                    {
                        presenter.ReplyFlechazo(index, reply);
                        frame.Open(Page.Chat, index);
                    }, TextSize.Body, 96, 14);
                }
            }

            if (match.CanInvite)
            {
                RectTransform invite = UiFactory.Column(frame.Body, "Invitar", 20, 10, Theme.FlechazoCard);
                Title(invite, presenter.Text("ui.flechazo.invitar"), TextSize.Subtitle, Theme.FlechazoInk);
                foreach (FlechazoPlaceView place in view.Places)
                {
                    int placeIndex = place.Index;
                    Button button = UiFactory.MakeButton(invite, Capital(place.Name) + "\n" + place.Note, Theme.FlechazoBack, Theme.FlechazoInk, () =>
                    {
                        presenter.InviteFlechazo(index, placeIndex);
                        frame.Open(Page.Chat, index);
                    }, TextSize.Body, 110, 14);
                    button.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
                }

                UiFactory.Label(invite, presenter.Text("ui.flechazo.invitar_nota"), TextSize.Note, Theme.FlechazoMuted);
            }

            if (match.Stage == FlechazoMatchStage.Met)
            {
                int personId = match.PersonId;
                UiFactory.MakeButton(frame.Body, presenter.Text("ui.flechazo.mensajito"), Theme.FlechazoCard, Theme.FlechazoAccent, () => frame.OpenChat(personId),
                    TextSize.Body, 96, 14);
            }

            UiFactory.MakeButton(frame.Body, presenter.Text("ui.flechazo.volver"), Theme.FlechazoBack, Theme.FlechazoMuted, () => frame.Open(Page.Matches, -1),
                TextSize.Note, 92, 8);
        }

        /// <summary>A quién ves: mujeres, hombres o todos; las edades; y lo que muestra tu perfil.</summary>
        private static void DrawSettings(Frame frame, FlechazoView view)
        {
            LifePresenter presenter = frame.Presenter;
            Title(frame.Body, presenter.Text("ui.flechazo.a_quien"), TextSize.Subtitle, Theme.FlechazoInk);
            RectTransform who = Row(frame.Body, "A quién", 10);
            Choice(frame, who, presenter.Text("ui.flechazo.mujeres"), view, FlechazoShow.Women, view.MinAge, view.MaxAge);
            Choice(frame, who, presenter.Text("ui.flechazo.hombres"), view, FlechazoShow.Men, view.MinAge, view.MaxAge);
            Choice(frame, who, presenter.Text("ui.flechazo.todos"), view, FlechazoShow.Everyone, view.MinAge, view.MaxAge);

            Space(frame.Body, 12f);
            UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.edad", view.MinAge, view.MaxAge), TextSize.Body, Theme.FlechazoInk, FontStyles.Bold, Face.Mono);
            RectTransform ages = Row(frame.Body, "Edades", 8);
            AgeButton(frame, ages, presenter.Text("ui.flechazo.desde_menos"), view, view.MinAge - 1, view.MaxAge);
            AgeButton(frame, ages, presenter.Text("ui.flechazo.desde_mas"), view, view.MinAge + 1, view.MaxAge);
            AgeButton(frame, ages, presenter.Text("ui.flechazo.hasta_menos"), view, view.MinAge, view.MaxAge - 1);
            AgeButton(frame, ages, presenter.Text("ui.flechazo.hasta_mas"), view, view.MinAge, view.MaxAge + 1);

            Space(frame.Body, 12f);
            UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.distancia"), TextSize.Body, Theme.FlechazoInk);
            UiFactory.Label(frame.Body, presenter.Text("ui.flechazo.cambios_nota"), TextSize.Note, Theme.FlechazoMuted);
            RectTransform note = UiFactory.Column(frame.Body, "Tu perfil", 20, 0, Theme.FlechazoCard);
            UiFactory.Label(note, presenter.Text("ui.flechazo.perfil_nota"), TextSize.Note, Theme.FlechazoInk);
        }

        private static void Choice(Frame frame, RectTransform row, string text, FlechazoView view, FlechazoShow show, int min, int max)
        {
            bool chosen = view.Show == show;
            Button button = UiFactory.MakeButton(row, (chosen ? "✓ " : string.Empty) + text, chosen ? Theme.FlechazoAccent : Theme.FlechazoCard,
                chosen ? Theme.FlechazoAccentInk : Theme.FlechazoInk, () =>
                {
                    frame.Presenter.SetFlechazoSearch(show, min, max);
                    frame.Open(Page.Settings, -1);
                }, TextSize.Note, 92, 8);
            button.GetComponentInChildren<TextMeshProUGUI>().fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
        }

        private static void AgeButton(Frame frame, RectTransform row, string text, FlechazoView view, int min, int max)
        {
            bool valid = min >= FlechazoView.YoungestAge && max <= FlechazoView.OldestAge && min <= max;
            Button button = UiFactory.MakeButton(row, text, Theme.FlechazoCard, valid ? Theme.FlechazoInk : Theme.FlechazoMuted, () =>
            {
                if (valid)
                {
                    frame.Presenter.SetFlechazoSearch(view.Show, min, max);
                    frame.Open(Page.Settings, -1);
                }
            }, TextSize.Note, 92, 6);
            button.interactable = valid;
        }

        /// <summary>Una burbuja de la conversación: las tuyas a la derecha y en el color de Flechazo; las suyas a la izquierda.</summary>
        private static void Bubble(RectTransform parent, string text, bool mine)
        {
            RectTransform row = Row(parent, mine ? "Tuya" : "Suya", 0);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            if (mine)
            {
                Gap(row);
            }

            RectTransform bubble = UiFactory.Column(row, "Burbuja", 20, 0, mine ? Theme.FlechazoAccent : Theme.FlechazoCard);
            LayoutElement width = bubble.gameObject.AddComponent<LayoutElement>();
            width.preferredWidth = 560f;
            width.flexibleWidth = 0;
            UiFactory.Label(bubble, text, TextSize.Body, mine ? Theme.FlechazoAccentInk : Theme.FlechazoInk);
            if (!mine)
            {
                Gap(row);
            }
        }

        private static void Gap(RectTransform row) =>
            UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        /// <summary>Un titular en Fraunces, la letra de Flechazo (si falta, la del juego).</summary>
        private static TextMeshProUGUI Title(Transform parent, string text, int size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, color, FontStyles.Bold, Face.Title);
            TMP_FontAsset? brand = Fonts.Brand("flechazo", true);
            if (brand != null)
            {
                label.font = brand;
                label.fontStyle = FontStyles.Normal;
            }

            return label;
        }

        private static FlechazoMatchView? Find(FlechazoView view, int matchIndex)
        {
            foreach (FlechazoMatchView match in view.Matches)
            {
                if (match.Index == matchIndex)
                {
                    return match;
                }
            }

            return null;
        }

        /// <summary>"Valentina" de "Valentina, 27".</summary>
        private static string FirstName(string name)
        {
            int comma = name.IndexOf(',');
            return comma < 0 ? name : name.Substring(0, comma);
        }

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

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
