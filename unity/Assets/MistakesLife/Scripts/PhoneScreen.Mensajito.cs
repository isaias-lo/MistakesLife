#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Mensajito con vida (apps del celular, PR 2; bocetos MensajitoChats y MensajitoChatA aprobados
    /// por Isaias el 27-12-2026): la lista con caras, filtros, fijados arriba y archivados abajo, y el
    /// botón verde de nuevo chat; la conversación con la cara en la cabecera, "escribiendo…", fotos,
    /// notas de voz con lo que dicen escrito, el visto ✓✓, y abajo las respuestas cortas que dicen qué
    /// cambian, el dado y lo que pasa si la dejas en visto (opción A e idea 11).
    /// Blanca con el verde de la app de día; verde muy oscuro de noche (nunca negro).
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const float ChatFace = 118f;
        private const float GroupFace = 82f;
        private const float HeadFace = 96f;
        private const float BackArrowWidth = 72f;
        private const float UnreadBadge = 52f;
        private const float NewChatSize = 136f;
        private const float NewChatMargin = 36f;
        private const float RowIcon = 52f;
        private const float SeenIcon = 36f;
        private const float VoiceIcon = 44f;
        private const float VoiceWidth = 600f;
        private const int VoiceBars = 26;
        private const int ChatPhotoWidth = 620;
        private const int ChatPhotoHeight = 400;
        private const float ChatPhotoLower = 0f;
        private const int ChipEdge = 4;
        private const int ChipPadding = 30;

        /// <summary>Cuánto se ve "escribiendo…" antes de que llegue lo que te contesta (se apaga con el movimiento).</summary>
        private const float TypingSeconds = 0.9f;

        private const int FilterAll = 0;
        private const int FilterUnread = 1;
        private const int FilterGroups = 2;

        /// <summary>El filtro elegido arriba de la lista (Todos, No leídos, Grupos); se recuerda mientras dure el juego.</summary>
        private static int _chatFilter;

        private RectTransform? _chatHead;
        private RectTransform? _newChat;
        private YearPhotos? _chatPhotos;

        /// <summary>Saca lo que Mensajito pone fuera de la lista: la cabecera con la cara y el botón flotante.</summary>
        private void ClearChatLayers()
        {
            if (_chatHead != null)
            {
                UnityEngine.Object.Destroy(_chatHead.gameObject);
                _chatHead = null;
            }

            if (_newChat != null)
            {
                UnityEngine.Object.Destroy(_newChat.gameObject);
                _newChat = null;
            }
        }

        /// <summary>Los colores de Mensajito: cabecera y lista del color de la app; la conversación sobre papel.</summary>
        private void MsjTheme(bool conversation)
        {
            _screenImage.color = Theme.MsjBack;
            _scrollImage.color = conversation ? Theme.MsjWallpaper : Theme.MsjBack;
            _appBarImage.color = Theme.MsjBack;
            _appTitle.color = Theme.MsjInk;
            _clock.color = Theme.MsjInk;
            _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.MsjGreen;
            VerticalLayoutGroup body = _body.GetComponent<VerticalLayoutGroup>();
            body.padding = conversation ? new RectOffset(24, 24, 20, 32) : new RectOffset(0, 0, 8, (int)(NewChatSize + (NewChatMargin * 2f)));
            body.spacing = conversation ? 14 : 0;
        }

        /// <summary>
        /// La lista de chats (boceto MensajitoChats): filtros, "Fijados" con su chincheta, los demás
        /// del más nuevo al más viejo, "Archivados" al final y el botón verde para escribirle a alguien.
        /// </summary>
        private void DrawChats()
        {
            LifePresenter presenter = _presenter!;
            Prepare(home: false, title: presenter.Text("ui.mensajito.chats"), back: DrawHome, logoId: "mensajito");
            MsjTheme(conversation: false);
            NewChatButton();

            var all = new List<ChatSummaryView>();
            ChatSummaryView? family = presenter.FamilyGroupSummary();
            if (family != null)
            {
                all.Add(family);
            }

            all.AddRange(presenter.Chats());
            ChatFilters(all.Count(c => c.Unread > 0));

            List<ChatSummaryView> shown = _chatFilter == FilterUnread ? all.Where(c => c.Unread > 0).ToList()
                : _chatFilter == FilterGroups ? all.Where(c => c.IsGroup).ToList()
                : all.Where(c => !c.Archived).ToList();
            if (shown.Count == 0)
            {
                string key = _chatFilter == FilterUnread ? "ui.mensajito.sin_no_leidos" : _chatFilter == FilterGroups ? "ui.mensajito.sin_grupos" : "ui.mensajito.vacio";
                ChatEmpty(presenter.Text(key));
            }

            List<ChatSummaryView> pinned = shown.Where(c => c.Pinned).ToList();
            List<ChatSummaryView> others = shown.Where(c => !c.Pinned).ToList();
            if (pinned.Count > 0 && others.Count > 0)
            {
                ChatSection(presenter.Text("ui.mensajito.fijados"), "mensajito.fijado");
            }

            foreach (ChatSummaryView chat in pinned)
            {
                ChatRow(chat);
            }

            if (pinned.Count > 0 && others.Count > 0)
            {
                ChatLine();
            }

            foreach (ChatSummaryView chat in others)
            {
                ChatRow(chat);
            }

            int archived = all.Count(c => c.Archived);
            if (_chatFilter == FilterAll && archived > 0)
            {
                string label = archived == 1 ? presenter.Text("ui.mensajito.archivados_uno") : presenter.Text("ui.mensajito.archivados", archived);
                IconRow(label, "mensajito.archivados", DrawArchived);
            }
        }

        /// <summary>Los chats archivados: los que ya nadie escribe hace más de un año.</summary>
        private void DrawArchived()
        {
            LifePresenter presenter = _presenter!;
            Prepare(home: false, title: presenter.Text("ui.mensajito.archivados.titulo"), back: DrawChats, logoId: "mensajito");
            MsjTheme(conversation: false);
            foreach (ChatSummaryView chat in presenter.Chats().Where(c => c.Archived))
            {
                ChatRow(chat);
            }
        }

        /// <summary>Todos, No leídos · N y Grupos: pastillas del tamaño de un dedo.</summary>
        private void ChatFilters(int unread)
        {
            LifePresenter presenter = _presenter!;
            RectTransform row = UiFactory.Child(_body, "Filtros");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 20, 12);
            layout.spacing = 18;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            string unreadLabel = unread > 0 ? presenter.Text("ui.mensajito.filtro.no_leidos", unread) : presenter.Text("ui.mensajito.filtro.no_leidos_cero");
            (string Text, int Filter)[] filters =
            {
                (presenter.Text("ui.mensajito.filtro.todos"), FilterAll),
                (unreadLabel, FilterUnread),
                (presenter.Text("ui.mensajito.filtro.grupos"), FilterGroups),
            };
            foreach ((string text, int filter) in filters)
            {
                bool chosen = _chatFilter == filter;
                int pick = filter;
                Button pill = UiFactory.MakeButton(row, text, chosen ? Theme.MsjGreen : Theme.MsjSoft, chosen ? Theme.MsjOnGreen : Theme.MsjSoftInk, () =>
                {
                    _chatFilter = pick;
                    DrawChats();
                }, TextSize.Note, 88, 32);
                pill.GetComponent<Image>().pixelsPerUnitMultiplier = 0.35f;
                TextMeshProUGUI label = pill.GetComponentInChildren<TextMeshProUGUI>();
                label.fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
                NoWrap(label);
                pill.GetComponent<LayoutElement>().flexibleWidth = 0;
            }
        }

        /// <summary>El rótulo "FIJADOS" con su chincheta.</summary>
        private void ChatSection(string text, string icon)
        {
            RectTransform row = UiFactory.Child(_body, "Rotulo " + text);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 18, 2);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Icons.Place(row, icon, 34f, Theme.MsjMuted);
            TextMeshProUGUI label = UiFactory.Label(row, text.ToUpperInvariant(), TextSize.Note, Theme.MsjMuted, FontStyles.Bold, Face.Mono);
            NoWrap(label);
        }

        /// <summary>La línea fina entre los fijados y los demás.</summary>
        private void ChatLine()
        {
            RectTransform holder = UiFactory.Child(_body, "Linea");
            HorizontalLayoutGroup layout = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            RectTransform line = UiFactory.Child(holder, "Raya");
            line.gameObject.AddComponent<Image>().color = Theme.MsjLine;
            LayoutElement size = line.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
        }

        private void ChatEmpty(string text)
        {
            Space(_body, 60f);
            RectTransform holder = UiFactory.Column(_body, "Vacio", 40, 0);
            TextMeshProUGUI empty = UiFactory.Label(holder, text, TextSize.Body, Theme.MsjMuted);
            empty.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Una fila de la lista: la cara (o dos, si es un grupo), el nombre, cuándo, el último mensaje y el globo verde.</summary>
        private void ChatRow(ChatSummaryView chat)
        {
            LifePresenter presenter = _presenter!;
            int otherId = chat.OtherId;
            RectTransform row = TouchRow("Chat", () => DrawConversation(otherId));
            if (chat.IsGroup)
            {
                GroupAvatar(row, chat.GroupFaces);
            }
            else
            {
                PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
                Pieces.FaceShape(row, photos.Of(presenter, otherId), ChatFace);
            }

            bool fresh = chat.Unread > 0;
            RectTransform text = UiFactory.Column(row, "Texto del chat", 0, 6);
            LayoutElement grow = text.gameObject.AddComponent<LayoutElement>();
            grow.flexibleWidth = 1;
            grow.minWidth = 0;

            RectTransform top = Line(text, "Quien y cuando");
            TextMeshProUGUI name = UiFactory.Label(top, chat.Name, TextSize.Body, Theme.MsjInk, FontStyles.Normal, Face.Title);
            NoWrap(name);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI when = UiFactory.Label(top, chat.When.ToLower(System.Globalization.CultureInfo.CurrentCulture), TextSize.Note, fresh ? Theme.MsjGreen : Theme.MsjMuted, fresh ? FontStyles.Bold : FontStyles.Normal);
            NoWrap(when);

            RectTransform bottom = Line(text, "Ultimo mensaje");
            string last = chat.LastFromPlayer ? presenter.Text("ui.mensajito.tu", chat.LastMessage) : chat.LastMessage;
            TextMeshProUGUI preview = UiFactory.Label(bottom, last, TextSize.Body, fresh ? Theme.MsjInk : Theme.MsjMuted, fresh ? FontStyles.Bold : FontStyles.Normal);
            NoWrap(preview);
            preview.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (fresh)
            {
                RectTransform badge = UiFactory.Child(bottom, "No leidos");
                LayoutElement size = badge.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = UnreadBadge;
                size.minHeight = size.preferredHeight = UnreadBadge;
                Circle(badge.gameObject, Theme.MsjGreen, UnreadBadge);
                TextMeshProUGUI count = UiFactory.Label(badge, chat.Unread > MaxBadge ? MaxBadge + "+" : chat.Unread.ToString(), TextSize.Note, Theme.MsjOnGreen, FontStyles.Bold, Face.Mono);
                count.alignment = TextAlignmentOptions.Center;
                UiFactory.Stretch(count.rectTransform);
                NoWrap(count);
            }
        }

        /// <summary>La foto de un grupo: dos caras montadas, la segunda abajo a la derecha con un borde del fondo.</summary>
        private void GroupAvatar(RectTransform row, IReadOnlyList<int> people)
        {
            RectTransform box = UiFactory.Child(row, "Caras del grupo");
            LayoutElement size = box.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = size.minHeight = size.preferredHeight = ChatFace;
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            for (int i = 0; i < people.Count && i < 2; i++)
            {
                bool second = i == 1;
                Vector2 corner = second ? Vector2.zero : new Vector2(0f, 1f);
                if (second)
                {
                    // El borde blanco (o verde oscuro de noche) que separa las dos caras.
                    RectTransform edge = UiFactory.Child(box, "Borde");
                    edge.anchorMin = edge.anchorMax = edge.pivot = new Vector2(1f, 0f);
                    edge.sizeDelta = new Vector2(GroupFace + 10f, GroupFace + 10f);
                    edge.anchoredPosition = new Vector2(5f, -5f);
                    Image disc = edge.gameObject.AddComponent<Image>();
                    disc.sprite = Icons.Get(Icons.Disc);
                    disc.color = Theme.MsjBack;
                    disc.raycastTarget = false;
                    corner = new Vector2(1f, 0f);
                }

                RectTransform face = Pieces.FaceShape(box, photos.Of(_presenter!, people[i]), GroupFace);
                face.GetComponent<LayoutElement>().ignoreLayout = true;
                face.anchorMin = face.anchorMax = face.pivot = corner;
                face.anchoredPosition = Vector2.zero;
            }
        }

        /// <summary>Una fila con un dibujo en vez de cara: "Archivados · 12 chats que ya no escriben".</summary>
        private void IconRow(string text, string icon, Action open)
        {
            RectTransform row = TouchRow("Fila " + icon, open);
            RectTransform slot = UiFactory.Child(row, "Dibujo");
            LayoutElement size = slot.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = ChatFace;
            size.minHeight = size.preferredHeight = RowIcon;
            Image image = Icons.Place(slot, icon, RowIcon, Theme.MsjMuted);
            image.GetComponent<LayoutElement>().ignoreLayout = true;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = Vector2.zero;
            TextMeshProUGUI label = UiFactory.Label(row, text, TextSize.Body, Theme.MsjMuted);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Una fila que se toca entera, del color de la lista.</summary>
        private RectTransform TouchRow(string name, Action open)
        {
            RectTransform row = UiFactory.Child(_body, name);
            Image back = row.gameObject.AddComponent<Image>();
            back.color = Theme.MsjBack;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => open());
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 18, 18);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static RectTransform Line(RectTransform parent, string name)
        {
            RectTransform line = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return line;
        }

        /// <summary>El botón verde redondeado de abajo a la derecha: escribirle tú primero a alguien.</summary>
        private void NewChatButton()
        {
            _newChat = UiFactory.Child(_screen, "Nuevo chat");
            _newChat.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _newChat.anchorMin = _newChat.anchorMax = _newChat.pivot = new Vector2(1f, 0f);
            _newChat.sizeDelta = new Vector2(NewChatSize, NewChatSize);
            _newChat.anchoredPosition = new Vector2(-NewChatMargin, NewChatMargin + 48f);
            Image back = UiFactory.RoundedImage(_newChat.gameObject, Theme.MsjGreen);
            back.pixelsPerUnitMultiplier = 0.7f;
            Button button = _newChat.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(DrawContacts);
            Image icon = Icons.Place(_newChat, "mensajito.nuevo", 64f, Theme.MsjOnGreen);
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// "Nuevo chat": la gente de tu vida a la que puedes escribirle (familia, pareja, amigos,
        /// colegas), con su cara. Tocar a alguien abre su conversación, aunque nunca se hayan escrito.
        /// </summary>
        private void DrawContacts()
        {
            LifePresenter presenter = _presenter!;
            Prepare(home: false, title: presenter.Text("ui.mensajito.nuevo_chat"), back: DrawChats, logoId: "mensajito");
            MsjTheme(conversation: false);

            IReadOnlyList<ChatContactView> contacts = presenter.ChatContacts();
            if (contacts.Count == 0)
            {
                ChatEmpty(presenter.Text("ui.mensajito.sin_contactos"));
                return;
            }

            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            foreach (ChatContactView contact in contacts)
            {
                int otherId = contact.OtherId;
                RectTransform row = TouchRow("Contacto", () => DrawConversation(otherId));
                Pieces.FaceShape(row, photos.Of(presenter, otherId), ChatFace);
                RectTransform text = UiFactory.Column(row, "Texto del contacto", 0, 4);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TextMeshProUGUI name = UiFactory.Label(text, contact.Name, TextSize.Body, Theme.MsjInk, FontStyles.Normal, Face.Title);
                NoWrap(name);
                if (contact.Relation.Length > 0 && contact.Relation != contact.Name)
                {
                    TextMeshProUGUI relation = UiFactory.Label(text, contact.Relation, TextSize.Note, Theme.MsjMuted);
                    NoWrap(relation);
                }
            }
        }

        private void DrawConversation(int otherId) => DrawConversation(otherId, false);

        /// <summary>
        /// La conversación (boceto MensajitoChatA). Con <paramref name="typing"/>, lo último que te
        /// contestaron aparece después de un momento de "escribiendo…", como en las apps de verdad.
        /// </summary>
        private void DrawConversation(int otherId, bool typing)
        {
            if (otherId == LifePresenter.FamilyGroupId)
            {
                DrawFamilyGroup();
                return;
            }

            LifePresenter presenter = _presenter!;
            presenter.ReadChat(otherId);
            Changed?.Invoke();
            ChatView? chat = presenter.Chat(otherId);
            if (chat == null)
            {
                DrawChats();
                return;
            }

            typing = typing && Moves.Enabled && chat.Messages.Count > 0 && !chat.Messages[chat.Messages.Count - 1].FromPlayer;
            Prepare(home: false, title: string.Empty, back: DrawChats, logoId: "mensajito");
            MsjTheme(conversation: true);
            ChatHead(chat, typing);

            int shown = typing ? chat.Messages.Count - 1 : chat.Messages.Count;
            string day = string.Empty;
            for (int i = 0; i < shown; i++)
            {
                ChatBubbleView message = chat.Messages[i];
                if (message.Day != day)
                {
                    day = message.Day;
                    DayPill(day);
                }

                ChatBubble(message);
            }

            if (chat.LeftOnRead && !typing)
            {
                // Te dejó en visto: leyó lo que le escribiste y no contestó.
                TextMeshProUGUI seen = UiFactory.Label(_body, presenter.Text("ui.mensajito.visto"), TextSize.Note, Theme.MsjMuted, FontStyles.Italic);
                seen.alignment = TextAlignmentOptions.Right;
            }

            if (typing)
            {
                // Un objeto dentro de la lista: si sales antes, se borra con ella y no vuelve a dibujar.
                RectTransform wait = UiFactory.Child(_body, "Escribiendo");
                Moves.Run(wait.gameObject, 0.01f, t =>
                {
                    if (t >= 1f)
                    {
                        DrawConversation(otherId, false);
                    }
                }, TypingSeconds);
            }
            else
            {
                Composer(chat);

                // Dos pasadas: la primera fija el ancho de las respuestas largas y la segunda su alto.
                LayoutRebuilder.ForceRebuildLayoutImmediate(_appNav);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_appNav);
            }

            ScrollToBottom();
        }

        /// <summary>La cabecera: la cara, el nombre, "escribiendo…" o cuándo estuvo, y Fijar o Soltar.</summary>
        private void ChatHead(ChatView chat, bool typing)
        {
            LifePresenter presenter = _presenter!;
            _appTitle.gameObject.SetActive(false);

            // Volver como flecha sola (boceto): deja espacio para la cara, el nombre y "escribiendo…".
            TextMeshProUGUI backLabel = _back.GetComponentInChildren<TextMeshProUGUI>();
            backLabel.text = "‹";
            backLabel.fontSize = TextSize.ScreenTitle;
            LayoutElement backSize = _back.GetComponent<LayoutElement>();
            backSize.minWidth = backSize.preferredWidth = BackArrowWidth;

            _chatHead = UiFactory.Child(_appBar, "Con quien");
            _chatHead.SetSiblingIndex(_appLogo.GetSiblingIndex());
            HorizontalLayoutGroup layout = _chatHead.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            LayoutElement grow = _chatHead.gameObject.AddComponent<LayoutElement>();
            grow.flexibleWidth = 1;
            grow.minWidth = 0;

            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            Pieces.FaceShape(_chatHead, photos.Of(presenter, chat.OtherId), HeadFace);
            RectTransform words = UiFactory.Column(_chatHead, "Nombre y estado", 0, 2);
            LayoutElement wordsSize = words.gameObject.AddComponent<LayoutElement>();
            wordsSize.flexibleWidth = 1;
            wordsSize.minWidth = 0;
            TextMeshProUGUI name = UiFactory.Label(words, chat.Name, TextSize.Body, Theme.MsjInk, FontStyles.Normal, Face.Title);
            NoWrap(name);
            string status = typing ? presenter.Text("ui.mensajito.escribiendo") : chat.Status;
            if (status.Length > 0)
            {
                bool green = typing || chat.Typing;
                TextMeshProUGUI state = UiFactory.Label(words, status, TextSize.Note, green ? Theme.MsjGreen : Theme.MsjMuted, green ? FontStyles.Bold : FontStyles.Normal);
                NoWrap(state);
            }

            if (!chat.Alive)
            {
                return;
            }

            // Fijar o soltar este chat (arriba de la lista): con su dibujo y su palabra, no solo el color.
            int otherId = chat.OtherId;
            bool pinned = chat.Pinned;
            Button pin = UiFactory.MakeButton(_appTools, presenter.Text(pinned ? "ui.mensajito.soltar" : "ui.mensajito.fijar"), pinned ? Theme.MsjSoft : Color.clear,
                Theme.MsjSoftInk, () =>
                {
                    presenter.PinChat(otherId, !pinned);
                    Changed?.Invoke();
                    DrawConversation(otherId);
                }, TextSize.Note, 88, 18);
            pin.GetComponent<Image>().pixelsPerUnitMultiplier = 0.35f;
            NoWrap(pin.GetComponentInChildren<TextMeshProUGUI>());
            pin.GetComponent<LayoutElement>().flexibleWidth = 0;
            Pieces.WithIcon(pin, "mensajito.fijado");

            // Fijar o Soltar nunca se corta: si falta espacio, se acorta el nombre.
            TextMeshProUGUI pinLabel = pin.GetComponentInChildren<TextMeshProUGUI>();
            float pinWidth = pinLabel.GetPreferredValues(pinLabel.text, Mathf.Infinity, Mathf.Infinity).x + Mathf.Round(pinLabel.fontSize * 1.25f) + 14f + 36f + 40f;
            pin.GetComponent<LayoutElement>().minWidth = pinWidth;
            pinLabel.overflowMode = TextOverflowModes.Overflow;
            _appTools.gameObject.SetActive(true);
        }

        /// <summary>El cartelito del día al centro ("ESTA SEMANA"), en letra de máquina.</summary>
        private void DayPill(string text)
        {
            RectTransform holder = UiFactory.Child(_body, "Cartelito del dia");
            HorizontalLayoutGroup center = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = false;
            center.childForceExpandHeight = false;
            RectTransform pill = UiFactory.Column(holder, "Fondo del cartelito", 0, 0, Theme.MsjDay);
            VerticalLayoutGroup pillLayout = pill.GetComponent<VerticalLayoutGroup>();
            pillLayout.padding = new RectOffset(24, 24, 8, 8);
            // Del ancho de su texto (si estira, el grupo le pasa todo el ancho de la fila).
            pillLayout.childForceExpandWidth = false;
            pill.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
            TextMeshProUGUI label = UiFactory.Label(pill, text.ToUpperInvariant(), TextSize.Note, Theme.MsjMuted, FontStyles.Normal, Face.Mono);
            label.alignment = TextAlignmentOptions.Center;
            NoWrap(label);
        }

        /// <summary>
        /// Una burbuja: la de la otra persona a la izquierda, la tuya a la derecha en verde con su
        /// visto (✓ le llegó, ✓✓ azul lo leyó). Puede traer una foto, una nota de voz o un comprobante.
        /// </summary>
        private void ChatBubble(ChatBubbleView message)
        {
            bool mine = message.FromPlayer;
            RectTransform row = UiFactory.Child(_body, mine ? "Mensaje tuyo" : "Mensaje");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if (mine)
            {
                Gap(row);
            }

            RectTransform bubble = UiFactory.Column(row, "Burbuja", 0, 10, mine ? Theme.MsjMine : Theme.MsjTheirs);
            bubble.GetComponent<Image>().pixelsPerUnitMultiplier = 1.4f;
            bubble.GetComponent<VerticalLayoutGroup>().padding = message.Photo != null ? new RectOffset(12, 12, 12, 16) : new RectOffset(26, 26, 18, 14);
            LayoutElement width = bubble.gameObject.AddComponent<LayoutElement>();
            width.flexibleWidth = 0;

            if (message.Photo != null)
            {
                width.preferredWidth = ChatPhotoWidth + 24;
                _chatPhotos ??= new YearPhotos(_parent, ChatPhotoWidth, ChatPhotoHeight, Theme.PhoneWallPhotoBack, ChatPhotoLower) { ShowMark = false };
                RectTransform frame = UiFactory.Child(bubble, "Foto");
                LayoutElement frameSize = frame.gameObject.AddComponent<LayoutElement>();
                frameSize.minHeight = frameSize.preferredHeight = ChatPhotoHeight;
                RawImage picture = frame.gameObject.AddComponent<RawImage>();
                picture.texture = _chatPhotos.Get(new YearPhotoView(message.Photo, string.Empty));
                picture.raycastTarget = false;
                RectTransform caption = UiFactory.Column(bubble, "Texto de la foto", 0, 0);
                caption.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(14, 14, 0, 0);
                UiFactory.Label(caption, message.Text, TextSize.Body, Theme.MsjInk).textWrappingMode = TextWrappingModes.Normal;
            }
            else if (message.IsVoice)
            {
                width.preferredWidth = VoiceWidth;
                VoiceNote(bubble, message);
            }
            else
            {
                UiFactory.Label(bubble, message.Text, TextSize.Body, Theme.MsjInk).textWrappingMode = TextWrappingModes.Normal;
            }

            if (message.Receipt != null && _presenter != null)
            {
                Pieces.TransferSlip(bubble, _presenter.Text("ui.chat.comprobante"), message.Receipt.Amount, message.Receipt.Detail);
            }

            if (mine)
            {
                RectTransform foot = Line(bubble, "Visto");
                foot.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
                UiFactory.Child(foot, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                Icons.Place(foot, message.Seen ? "mensajito.visto" : "mensajito.enviado", SeenIcon, message.Seen ? Theme.MsjSeen : Theme.MsjMuted);
            }
            else
            {
                Gap(row);
            }
        }

        /// <summary>
        /// La nota de voz: el triángulo, las rayitas y lo que dura; debajo, lo que dice escrito
        /// (en el juego no hay voces: nada depende solo del sonido).
        /// </summary>
        private static void VoiceNote(RectTransform bubble, ChatBubbleView message)
        {
            RectTransform top = Line(bubble, "Nota de voz");
            Icons.Place(top, "mensajito.voz", VoiceIcon, Theme.MsjGreen);
            RectTransform wave = UiFactory.Child(top, "Rayitas");
            HorizontalLayoutGroup bars = wave.gameObject.AddComponent<HorizontalLayoutGroup>();
            bars.spacing = 6;
            bars.childAlignment = TextAnchor.MiddleLeft;
            bars.childControlWidth = true;
            bars.childControlHeight = true;
            bars.childForceExpandWidth = true;
            bars.childForceExpandHeight = false;
            LayoutElement waveSize = wave.gameObject.AddComponent<LayoutElement>();
            waveSize.flexibleWidth = 1;
            waveSize.minHeight = waveSize.preferredHeight = VoiceIcon;
            int seed = message.Text.Length * 7;
            foreach (char c in message.Text)
            {
                seed = (seed * 31) + c;
            }

            for (int i = 0; i < VoiceBars; i++)
            {
                RectTransform bar = UiFactory.Child(wave, "Rayita");
                bar.gameObject.AddComponent<Image>().color = Theme.MsjWave;
                LayoutElement size = bar.gameObject.AddComponent<LayoutElement>();
                size.minWidth = 6;
                size.flexibleWidth = 1;
                size.minHeight = size.preferredHeight = 10 + (Math.Abs((seed >> (i % 24)) + (i * 13)) % 5 * 7);
            }

            TextMeshProUGUI length = UiFactory.Label(top, message.VoiceLength, TextSize.Note, Theme.MsjMuted, FontStyles.Normal, Face.Mono);
            NoWrap(length);
            TextMeshProUGUI words = UiFactory.Label(bubble, "“" + message.Text + "”", TextSize.Note, Theme.MsjMuted, FontStyles.Italic);
            words.textWrappingMode = TextWrappingModes.Normal;
        }

        /// <summary>
        /// Abajo, fijo: "RESPONDE" con el dado, las respuestas cortas con lo que cambia cada una y lo
        /// que pasa si no contestas; o lo que puedes escribirle tú primero; o por qué no hay nada que hacer.
        /// </summary>
        private void Composer(ChatView chat)
        {
            LifePresenter presenter = _presenter!;
            int otherId = chat.OtherId;
            _appNav.gameObject.SetActive(true);
            RectTransform panel = UiFactory.Column(_appNav, "Responde", 0, 14, Theme.MsjComposer);
            panel.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 28, 20, 24);

            if (chat.ReplyOptions.Count > 0)
            {
                RectTransform head = Line(panel, "Rotulo y dado");
                TextMeshProUGUI title = UiFactory.Label(head, presenter.Text("ui.mensajito.responde").ToUpperInvariant(), TextSize.Note, Theme.MsjMuted, FontStyles.Bold, Face.Mono);
                NoWrap(title);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                int dice = chat.DiceReply;
                if (dice >= 0)
                {
                    Button roll = UiFactory.MakeButton(head, presenter.Text("ui.mensajito.al_azar"), Theme.MsjChip, Theme.MsjInk, () => Reply(otherId, dice), TextSize.Note, 88, 26);
                    roll.GetComponent<Image>().pixelsPerUnitMultiplier = 0.35f;
                    roll.GetComponent<LayoutElement>().flexibleWidth = 0;
                    NoWrap(roll.GetComponentInChildren<TextMeshProUGUI>());
                    Pieces.WithIcon(roll, "mensajito.dado");
                }

                var chips = new List<RectTransform>();
                for (int i = 0; i < chat.ReplyOptions.Count; i++)
                {
                    int reply = i;
                    ChatReplyOptionView option = chat.ReplyOptions[i];
                    chips.Add(ReplyChip(panel, option.Text, EffectsLine(option.Effects), () => Reply(otherId, reply)));
                }

                FlowChips(panel, chips);
                if (chat.IgnoreWarning.Length > 0)
                {
                    string effect = chat.IgnoreEffect == null ? string.Empty : " · " + EffectsLine(new[] { chat.IgnoreEffect });
                    TextMeshProUGUI warning = UiFactory.Label(panel, chat.IgnoreWarning + effect, TextSize.Note, Theme.MsjMuted);
                    warning.richText = true;
                    warning.textWrappingMode = TextWrappingModes.Normal;
                }
            }
            else if (chat.Openers.Count > 0)
            {
                // Escribirle tú primero: lo que contesta depende de lo que siente por ti.
                TextMeshProUGUI title = UiFactory.Label(panel, presenter.Text("ui.mensajito.que_escribir").ToUpperInvariant(), TextSize.Note, Theme.MsjMuted, FontStyles.Bold, Face.Mono);
                NoWrap(title);
                var chips = new List<RectTransform>();
                foreach (ChatOpenerView opener in chat.Openers)
                {
                    string openerId = opener.Id;
                    chips.Add(ReplyChip(panel, opener.Text, null, () =>
                    {
                        presenter.WriteChat(otherId, openerId);
                        Changed?.Invoke();
                        DrawConversation(otherId, true);
                    }));
                }

                FlowChips(panel, chips);
            }
            else
            {
                string note = chat.WaitingAnswer ? presenter.Text("ui.mensajito.esperando")
                    : chat.ReplyAfterEvent ? presenter.Text("ui.mensajito.despues_del_evento")
                    : presenter.Text("ui.mensajito.nada_pendiente");
                TextMeshProUGUI nothing = UiFactory.Label(panel, note, TextSize.Note, Theme.MsjMuted);
                nothing.alignment = TextAlignmentOptions.Center;
                nothing.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private void Reply(int otherId, int reply)
        {
            _presenter!.ReplyChat(otherId, reply);
            Changed?.Invoke();
            DrawConversation(otherId);
        }

        /// <summary>"▲ Mamá · ▼ tu energía" con su color, o "sin cambios": la flecha va siempre con palabras.</summary>
        private string EffectsLine(IReadOnlyList<GroupEffectView> effects)
        {
            if (effects.Count == 0)
            {
                return Tint(_presenter!.Text("ui.mensajito.sin_cambios"), Theme.MsjMuted);
            }

            return string.Join(" · ", effects.Select(e => Tint((e.Up ? "▲ " : "▼ ") + e.Text, e.Up ? Theme.Good : Theme.Bad)));
        }

        private static string Tint(string text, Color color) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

        /// <summary>Una respuesta corta: blanca con borde verde, el texto y, debajo, lo que cambia.</summary>
        private RectTransform ReplyChip(RectTransform parent, string text, string? effects, Action pick)
        {
            RectTransform chip = UiFactory.Child(parent, "Respuesta");
            Image edge = Pieces.Bordered(chip, Theme.MsjGreen, Theme.MsjChip, ChipEdge, 0.45f);
            Button button = chip.gameObject.AddComponent<Button>();
            button.targetGraphic = edge;
            button.onClick.AddListener(() => pick());
            VerticalLayoutGroup layout = chip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(ChipPadding, ChipPadding, 14, 14);
            layout.spacing = 2;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            chip.gameObject.AddComponent<LayoutElement>().minHeight = 100;
            TextMeshProUGUI label = UiFactory.Label(chip, text, TextSize.Note, Theme.MsjInk, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.Normal;
            if (effects != null)
            {
                TextMeshProUGUI change = UiFactory.Label(chip, effects, TextSize.Note, Theme.MsjMuted, FontStyles.Normal, Face.Mono);
                change.richText = true;
                change.textWrappingMode = TextWrappingModes.Normal;
            }

            return chip;
        }

        /// <summary>
        /// Acomoda las respuestas en filas, como palabras en un párrafo: tantas por fila como quepan
        /// (Unity no tiene "flex-wrap").
        /// </summary>
        private void FlowChips(RectTransform parent, List<RectTransform> chips)
        {
            const float spacing = 16f;
            float available = Mathf.Max(400f, _screen.rect.width - 56f);
            RectTransform? row = null;
            float used = 0f;
            foreach (RectTransform chip in chips)
            {
                float width = ChipWidth(chip, available);
                if (row == null || used + spacing + width > available)
                {
                    row = UiFactory.Child(parent, "Fila de respuestas");
                    HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    layout.spacing = spacing;
                    layout.childAlignment = TextAnchor.UpperLeft;
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = false;
                    // Sin estirar: un grupo que estira le pide a la franja de abajo todo el alto que sobra.
                    layout.childForceExpandHeight = false;
                    used = -spacing;
                }

                chip.SetParent(row, false);
                if (width < available)
                {
                    // Cabe en una línea: sin cortar, así el alto no depende de cuándo Unity mide el ancho.
                    foreach (TextMeshProUGUI label in chip.GetComponentsInChildren<TextMeshProUGUI>())
                    {
                        label.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }

                LayoutElement size = chip.GetComponent<LayoutElement>();
                size.preferredWidth = width;
                size.flexibleWidth = 0;
                used += spacing + width;
            }
        }

        /// <summary>Lo que mide una respuesta: su línea más larga más el margen, sin pasarse del ancho.</summary>
        private static float ChipWidth(RectTransform chip, float available)
        {
            float widest = 0f;
            foreach (TextMeshProUGUI label in chip.GetComponentsInChildren<TextMeshProUGUI>())
            {
                widest = Mathf.Max(widest, label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x);
            }

            return Mathf.Min(available, Mathf.Ceil(widest) + (ChipPadding * 2) + 4f);
        }
    }
}
