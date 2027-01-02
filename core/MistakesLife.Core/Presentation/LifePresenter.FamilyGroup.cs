using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El grupo "Familia" de Mensajito (idea 34, con las ideas 36, 37, 38 y 40).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El id con que las listas y los avisos nombran al grupo de la familia, en vez del de una persona.</summary>
        public const int FamilyGroupId = -2;

        /// <summary>La fila del grupo en la lista de chats, o null si no hay grupo.</summary>
        public ChatSummaryView? FamilyGroupSummary()
        {
            World world = Session.World;
            Character player = world.Player;
            FamilyGroup? group = player.Chats?.Family;
            if (group == null || group.Messages.Count == 0 || !FamilyGroupRules.Exists(world, player))
            {
                return null;
            }

            GroupMessage last = group.Messages[group.Messages.Count - 1];
            bool mine = last.AuthorId == player.Id;
            string text = GroupText(last);
            return new ChatSummaryView(FamilyGroupId, T("ui.grupo.nombre"), string.Empty,
                Shorten(mine ? text : Text("ui.grupo.de", GroupName(last.AuthorId), text)), mine,
                WhenLabel(world.Date.WeeksSince(last.Date)), group.Unread, group.Awaiting != null, false)
            {
                IsGroup = true,
                Pinned = true,
                GroupFaces = GroupFaceIds(world, player, last.AuthorId),
            };
        }

        /// <summary>El grupo abierto, o null si no hay. Abrirlo no lo marca como leído: para eso, <see cref="ReadFamilyGroup"/>.</summary>
        public FamilyGroupView? FamilyGroup()
        {
            World world = Session.World;
            Character player = world.Player;
            FamilyGroup? group = player.Chats?.Family;
            if (group == null || !FamilyGroupRules.Exists(world, player))
            {
                return null;
            }

            List<GroupPersonView> members = FamilyGroupRules.Members(world, player)
                .Select(m => new GroupPersonView(m.Id, m.FirstName, FamilyRelation(player, m)))
                .ToList();
            bool eventFirst = Session.Pending != null;
            GroupMessageDefinition? awaiting = group.Awaiting == null ? null : Session.Content.GroupMessage(group.Awaiting);
            Character? author = awaiting == null ? null : Find(group.AwaitingFrom);

            var bubbles = new List<GroupBubbleView>();
            GroupMessage? waiting = awaiting == null ? null : group.Messages.LastOrDefault(m => m.TextKey == awaiting.Id);
            foreach (GroupMessage message in group.Messages)
            {
                bubbles.Add(GroupBubble(player, message, message == waiting ? awaiting : null));
            }

            var replies = new List<GroupReplyView>();
            GroupReplyView? leave = null;
            if (awaiting != null && author != null && !eventFirst)
            {
                replies.AddRange(awaiting.Replies.Select(r => new GroupReplyView(T(r.Id), GroupEffects(player, author, r, r.Mood, r.Energy))));
                leave = new GroupReplyView(T("ui.grupo.visto"),
                    awaiting.IfIgnored == null ? new List<GroupEffectView>() : GroupEffects(player, author, awaiting.IfIgnored, 0, 0));
            }

            IReadOnlyList<GroupRequestDefinition> requests = FamilyGroupRules.Requests(world, Session.Content, player);
            Character? friend = FamilyGroupRules.BirthdayFriend(world, player);
            return new FamilyGroupView(T("ui.grupo.nombre"), Text("ui.grupo.integrantes", string.Join(", ", members.Select(m => m.Name))), members,
                GroupPin(world, group), bubbles, replies, leave, awaiting?.Poll ?? false,
                eventFirst ? new List<ChatOpenerView>() : requests.Select(r => new ChatOpenerView(r.Id, T(r.ShortKey).Replace("{amigo}", friend?.FirstName ?? string.Empty))).ToList(),
                Text("ui.grupo.pedir.nota", GroupName(group.PinnedBy)),
                eventFirst && (awaiting != null || requests.Count > 0));
        }

        /// <summary>El jugador abre el grupo: ya leyó todo.</summary>
        public void ReadFamilyGroup() => Session.ReadFamilyGroup();

        /// <summary>Contesta (o vota) con la respuesta número <paramref name="replyIndex"/> de <see cref="FamilyGroupView.Replies"/>.</summary>
        public void ReplyFamilyGroup(int replyIndex) => Session.ReplyFamilyGroup(replyIndex);

        public void LeaveFamilyGroupOnRead() => Session.LeaveFamilyGroupOnRead();

        /// <summary>Pide cambiar el fin de semana con uno de los motivos de <see cref="FamilyGroupView.Requests"/>.</summary>
        public bool AskWeekendSwap(string requestId) => Session.AskWeekendSwap(requestId);

        private GroupPinView? GroupPin(World world, FamilyGroup group)
        {
            GroupMessageDefinition? pinned = group.Pinned == null ? null : Session.Content.GroupMessage(group.Pinned);
            if (pinned == null)
            {
                return null;
            }

            bool swapped = FamilyGroupRules.IsSwapped(world, group);
            return new GroupPinView(group.PinnedBy, Text("ui.grupo.fijado", GroupName(group.PinnedBy)),
                T(swapped ? pinned.ChangedKey : pinned.Id), swapped ? T(pinned.Id) : null);
        }

        private GroupBubbleView GroupBubble(Character player, GroupMessage message, GroupMessageDefinition? awaiting)
        {
            World world = Session.World;
            bool mine = message.AuthorId == player.Id;
            Character? author = Find(message.AuthorId);
            GroupMessageDefinition? definition = Session.Content.GroupMessage(message.TextKey);
            var bubble = new GroupBubbleView(message.AuthorId, mine ? string.Empty : GroupName(message.AuthorId),
                mine || author == null ? string.Empty : FamilyRelation(player, author), GroupText(message), mine, WhenLabel(world.Date.WeeksSince(message.Date)))
            {
                Forwarded = definition?.Forwarded ?? false,
                Poll = definition?.Poll == true ? new GroupPollView(message.Yes, message.No) : null,
                Photo = message.PhotoIds.Count > 0 ? GroupPhoto(player, message) : null,
            };
            if (awaiting != null)
            {
                bubble.ReadLabel = Text("ui.grupo.leido", FamilyGroupRules.ReadBy(world, player, message.AuthorId).Count)
                    + " · " + T(awaiting.Poll ? "ui.grupo.falta_voto" : "ui.grupo.falta_respuesta");
            }

            return bubble;
        }

        /// <summary>La foto de ese domingo con los que fueron (idea 36), con la edad que tenían.</summary>
        private FamilyPhotoView GroupPhoto(Character player, GroupMessage message)
        {
            var people = new List<FamilyNodeView>();
            var figures = new List<HomeMemberView>();
            foreach (Character person in message.PhotoIds.Select(id => Find(id)).Where(p => p != null).Select(p => p!).OrderBy(p => p.BirthDate.TotalWeeks))
            {
                bool you = person.Id == player.Id;
                int age = person.AgeInYears(message.Date);
                people.Add(new FamilyNodeView(person.Id, you ? T("ui.familia.tu") : person.FirstName, you ? string.Empty : FamilyRelation(player, person),
                    string.Empty, IsBlood(player, person), true, person.IsAlive, you));
                figures.Add(new HomeMemberView(person.Id, person.FirstName, string.Empty, age, StageOf(age), person.Sex == Sex.Female, you, HomeMemberView.HappyFrom)
                {
                    Face = FaceRules.Peek(Session.World, Session.Content, person),
                });
            }

            return new FamilyPhotoView(player.AgeInYears(message.Date), Text("ui.grupo.foto_de", GroupName(message.AuthorId)), people,
                new List<FamilyChangeView>(), new List<FamilyMomentView>(), false) { Figures = figures };
        }

        private List<GroupEffectView> GroupEffects(Character player, Character author, ChatFeelingsDefinition feelings, int mood, int energy)
        {
            var effects = new List<GroupEffectView>();
            void Add(int change, string who)
            {
                if (change != 0)
                {
                    effects.Add(new GroupEffectView(who, change > 0));
                }
            }

            string relation = FamilyRelation(player, author);
            Add(feelings.Affection + feelings.Trust + feelings.Respect - feelings.Resentment, player.IsChildOf(author.Id) ? relation : author.FirstName);
            Add(mood, T("ui.grupo.animo"));
            Add(energy, T("ui.grupo.energia"));
            return effects;
        }

        private string GroupName(int id) => Find(id)?.FirstName ?? string.Empty;

        private string GroupText(GroupMessage message)
        {
            string text = T(message.TextKey);
            return message.AboutId.HasValue ? text.Replace("{amigo}", GroupName(message.AboutId.Value)) : text;
        }
    }
}
