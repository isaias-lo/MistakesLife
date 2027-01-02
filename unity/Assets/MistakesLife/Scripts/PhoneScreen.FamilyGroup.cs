#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El grupo "Familia" dentro de Mensajito (idea 34, boceto A): su fila en la lista de chats y la conversación con el
    /// mensaje fijado, los votos, quién leyó y tus respuestas (ideas 36, 37, 38 y 40).
    /// </summary>
    public sealed partial class PhoneScreen
    {
        /// <summary>Cuántos mensajes del grupo se ven: los últimos, para no bajar por meses de conversación.</summary>
        private const int GroupMessagesShown = 7;

        /// <summary>Lo fijado del grupo, entre la barra de la app y los mensajes; vacío en todo lo demás.</summary>
        private RectTransform? _pinBar;

        /// <summary>Las fotos 3D que llegan al grupo.</summary>
        private FamilyPhotos? _groupPhotos;

        /// <summary>Para las capturas: abre Mensajito en el grupo de la familia.</summary>
        public void ShowFamilyGroup(LifePresenter presenter)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawFamilyGroup();
        }

        /// <summary>El grupo abierto. Al abrirlo ya leíste todo, y se nota si no contestas.</summary>
        private void DrawFamilyGroup()
        {
            LifePresenter presenter = _presenter!;
            FamilyGroupView? group = presenter.FamilyGroup();
            if (group == null)
            {
                DrawChats();
                return;
            }

            presenter.ReadFamilyGroup();
            Changed?.Invoke();
            Prepare(home: false, title: group.Name, back: DrawChats, logoId: "mensajito");
            ChatTheme(conversation: true);
            PeoplePhotos faces = _peoplePhotos ??= new PeoplePhotos(_parent);

            if (group.Pinned != null)
            {
                Pieces.GroupPin(PinBar(), group.Pinned);
                _pinBar!.gameObject.SetActive(true);
            }

            Pieces.GroupMembers(_appTools, group.Members.Select(m => (Texture?)faces.Of(presenter, m.Id)).ToList());
            _appTools.gameObject.SetActive(true);
            TextMeshProUGUI names = UiFactory.Label(_body, group.MembersLabel, TextSize.Note, Theme.PaperMutedInk);
            names.alignment = TextAlignmentOptions.Center;

            string day = string.Empty;
            foreach (GroupBubbleView message in group.Messages.Skip(group.Messages.Count - GroupMessagesShown))
            {
                if (message.Day != day)
                {
                    day = message.Day;
                    Pill(_body, day);
                }

                if (message.FromPlayer)
                {
                    Bubble(new ChatBubbleView(message.Text, true, message.Day));
                }
                else
                {
                    GroupMessage(presenter, faces, message);
                }
            }

            Space(_body, 8f);
            GroupActions(presenter, group);
            ScrollToBottom();
        }

        private void GroupMessage(LifePresenter presenter, PeoplePhotos faces, GroupBubbleView message)
        {
            string who = message.Relation.Length == 0 ? message.Name : message.Name + " · " + message.Relation;
            RectTransform bubble = Pieces.GroupBubble(_body, faces.Of(presenter, message.AuthorId), who,
                message.Forwarded ? presenter.Text("ui.grupo.reenviado") : null, message.Text);
            if (message.Poll != null)
            {
                int total = message.Poll.Yes.Count + message.Poll.No.Count;
                Pieces.GroupVote(bubble, presenter.Text("ui.grupo.voto.si"), message.Poll.Yes.Select(id => (Texture?)faces.Of(presenter, id)).ToList(), total);
                Pieces.GroupVote(bubble, presenter.Text("ui.grupo.voto.no"), message.Poll.No.Select(id => (Texture?)faces.Of(presenter, id)).ToList(), total);
            }

            if (message.Photo != null)
            {
                Pieces.GroupPhoto(bubble, (_groupPhotos ??= new FamilyPhotos(_parent)).Get(message.Photo));
            }

            if (message.ReadLabel.Length > 0)
            {
                UiFactory.Label(bubble, message.ReadLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
            }
        }

        /// <summary>Abajo: votar o contestar y dejarlo en visto; o, si nadie espera, pedir el cambio de fin de semana.</summary>
        private void GroupActions(LifePresenter presenter, FamilyGroupView group)
        {
            if (group.Replies.Count > 0)
            {
                UiFactory.Label(_body, presenter.Text(group.IsPoll ? "ui.grupo.votar" : "ui.grupo.responder"), TextSize.Note, Theme.PaperInk, FontStyles.Bold);
                for (int i = 0; i < group.Replies.Count; i++)
                {
                    int reply = i;
                    Pieces.GroupReply(_body, group.Replies[i], () =>
                    {
                        presenter.ReplyFamilyGroup(reply);
                        DrawFamilyGroup();
                    });
                }

                if (group.LeaveOnRead != null)
                {
                    Pieces.GroupReply(_body, group.LeaveOnRead, () =>
                    {
                        presenter.LeaveFamilyGroupOnRead();
                        DrawFamilyGroup();
                    });
                }

                return;
            }

            if (group.Requests.Count > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.grupo.pedir"), TextSize.Note, Theme.PaperInk, FontStyles.Bold);
                UiFactory.Label(_body, group.RequestNote, TextSize.Note, Theme.PaperMutedInk);
                foreach (ChatOpenerView request in group.Requests)
                {
                    string requestId = request.Id;
                    Pieces.GroupReply(_body, new GroupReplyView(request.Text, new List<GroupEffectView>()), () =>
                    {
                        presenter.AskWeekendSwap(requestId);
                        DrawFamilyGroup();
                    });
                }

                return;
            }

            TextMeshProUGUI nothing = UiFactory.Label(_body, presenter.Text(group.AfterEvent ? "ui.mensajito.despues_del_evento" : "ui.grupo.nada"),
                TextSize.Note, Theme.PaperMutedInk);
            nothing.alignment = TextAlignmentOptions.Center;
        }

        private RectTransform PinBar()
        {
            if (_pinBar == null)
            {
                _pinBar = Pieces.Stack(_screen, "Lo fijado", 0);
                _pinBar.SetSiblingIndex(_appBar.GetSiblingIndex() + 1);
            }

            return _pinBar;
        }

        /// <summary>Al dibujar otra cosa, el fijado se va.</summary>
        private void HidePinBar()
        {
            if (_pinBar != null)
            {
                UiFactory.Clear(_pinBar);
                _pinBar.gameObject.SetActive(false);
            }
        }

        /// <summary>Tu burbuja en el grupo de la familia (los colores de antes del rediseño de Mensajito).</summary>
        private void Bubble(ChatBubbleView message)
        {
            RectTransform row = UiFactory.Child(_body, message.FromPlayer ? "Mensaje tuyo" : "Mensaje");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // El hueco del otro lado: la burbuja crece con el texto hasta dejarle ese mínimo.
            if (message.FromPlayer)
            {
                Gap(row);
            }

            RectTransform bubble = UiFactory.Column(row, "Burbuja", 20, 0, message.FromPlayer ? Theme.BubbleMine : Theme.BubbleTheirs);
            bubble.GetComponent<Image>().pixelsPerUnitMultiplier = 1.4f;
            bubble.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
            TextMeshProUGUI text = UiFactory.Label(bubble, message.Text, TextSize.Body, Theme.PaperInk);
            text.textWrappingMode = TextWrappingModes.Normal;

            // Idea 56 (D8-E2c): el comprobante de la transferencia, como foto pegada al mensaje.
            if (message.Receipt != null && _presenter != null)
            {
                bubble.GetComponent<VerticalLayoutGroup>().spacing = 12;
                Pieces.TransferSlip(bubble, _presenter.Text("ui.chat.comprobante"), message.Receipt.Amount, message.Receipt.Detail);
            }

            if (!message.FromPlayer)
            {
                Gap(row);
            }
        }
    }
}
