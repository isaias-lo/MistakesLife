using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Las reglas del grupo "Familia" de Mensajito (ideas 34, 36, 37, 38 y 40): quién está, qué vota cada uno, quién lo
    /// leyó, y qué pasa al contestar, dejarlo en visto o pedir cambiar el fin de semana. Los plazos y cortes son
    /// decisiones de diseño (estimación, sin fuente); que un papá separado vea a sus hijos fin de semana por medio es el
    /// régimen que en la práctica se acuerda con la Ley 19.968 (Chile) y el artículo 652 del Código Civil (Argentina).
    /// </summary>
    public static class FamilyGroupRules
    {
        /// <summary>Un grupo tiene al menos dos personas además de ti: con una sola es un chat.</summary>
        public const int MinOthers = 2;

        /// <summary>Con este rencor hacia quien escribe, alguien no lee sus mensajes ni va a lo que invita.</summary>
        public const int IgnoresResentment = 30;

        /// <summary>Semanas que dura en el fijado un fin de semana cambiado.</summary>
        public const int SwapWeeks = 4;

        /// <summary>Con cuántas semanas de anticipación se habla del cumpleaños de un amigo.</summary>
        public const int BirthdayWeeks = 4;

        /// <summary>
        /// Quiénes están en el grupo además del jugador: con quien vive, su mamá y su papá aunque vivan en otra casa, la
        /// pareja que vive con cada uno, sus hermanos y sus hijos. Vivos y con edad para tener Mensajito, del mayor al menor.
        /// </summary>
        public static IReadOnlyList<Character> Members(World world, Character player)
        {
            var people = new List<Character>(HouseholdRules.LivingWith(world, player));
            foreach (Character parent in Parents(world, player))
            {
                people.Add(parent);
                if (StepParent(world, player, parent) is Character step)
                {
                    people.Add(step);
                }
            }

            people.AddRange(SiblingRules.All(world, player));
            people.AddRange(world.ChildrenOf(player.Id));
            return people
                .Where(p => p.Id != player.Id && p.IsAlive && p.AgeInYears(world.Date) >= ChatSystem.MinSenderAge)
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .OrderBy(p => p.BirthDate.TotalWeeks)
                .ThenBy(p => p.Id)
                .ToList();
        }

        /// <summary>Si el jugador tiene la app y una familia con la que hacer un grupo.</summary>
        public static bool Exists(World world, Character player) =>
            player.Phone != null && player.Phone.Has(ChatSystem.AppId) && Members(world, player).Count >= MinOthers;

        /// <summary>Quiénes del grupo ocupan ese lugar (ver <see cref="GroupMessageDefinition.Senders"/>).</summary>
        public static IReadOnlyList<Character> MembersAs(World world, Character player, string role)
        {
            IReadOnlyList<Character> members = Members(world, player);
            IEnumerable<int> ids;
            switch (role)
            {
                case "padrastro":
                    ids = Parents(world, player).Select(p => StepParent(world, player, p)).Where(p => p != null).Select(p => p!.Id);
                    break;
                case "abuelo":
                    ids = Parents(world, player).SelectMany(p => new[] { p.MotherId, p.FatherId }).Where(id => id.HasValue).Select(id => id!.Value);
                    break;
                default:
                    ids = ChatSystem.PeopleAs(world, player, role).Select(p => p.Id);
                    break;
            }

            var found = new HashSet<int>(ids);
            return members.Where(m => found.Contains(m.Id)).ToList();
        }

        /// <summary>Quiénes leyeron lo que escribió <paramref name="authorId"/> (idea 37), sin contarlo ni contar al jugador.</summary>
        public static IReadOnlyList<Character> ReadBy(World world, Character player, int authorId)
        {
            if (!world.TryGetCharacter(authorId, out Character? author))
            {
                return Array.Empty<Character>();
            }

            return Members(world, player)
                .Where(m => m.Id != authorId && RelationshipRules.Feelings(world, m, author).Resentment < IgnoresResentment)
                .ToList();
        }

        /// <summary>
        /// Los votos de los demás en una encuesta de <paramref name="author"/>: va quien es de su casa o su hijo y no le
        /// guarda rencor; quien fue su pareja no va; los demás no votan.
        /// </summary>
        internal static void Vote(World world, Character player, Character author, GroupMessage poll)
        {
            poll.Yes.Add(author.Id);
            IReadOnlyList<Character> home = HouseholdRules.LivingWith(world, author);
            foreach (Character member in Members(world, player).Where(m => m.Id != author.Id))
            {
                if (AreParentsApart(player, author, member))
                {
                    poll.No.Add(member.Id);
                }
                else if (member.IsChildOf(author.Id) || author.IsChildOf(member.Id) || member.PartnerId == author.Id || home.Any(h => h.Id == member.Id))
                {
                    bool goes = RelationshipRules.Feelings(world, member, author).Resentment < IgnoresResentment;
                    (goes ? poll.Yes : poll.No).Add(member.Id);
                }
            }
        }

        /// <summary>El jugador abre el grupo: ya leyó todo, y desde hoy se nota si no contesta.</summary>
        public static void Read(FamilyGroup group, GameDate date)
        {
            if (group.Awaiting != null && !group.AwaitingSeen)
            {
                group.AwaitingSeen = true;
                group.AwaitingSince = date;
            }

            group.Unread = 0;
        }

        /// <summary>El jugador contesta el mensaje que espera, con su respuesta número <paramref name="index"/>.</summary>
        public static void Reply(World world, ContentDatabase content, Character player, int index)
        {
            FamilyGroup group = Group(player);
            GroupMessageDefinition definition = AwaitingDefinition(content, group);
            if (index < 0 || index >= definition.Replies.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), $"El mensaje {definition.Id} no tiene respuesta número {index}.");
            }

            GroupReplyDefinition reply = definition.Replies[index];
            if (reply.Vote.Length > 0 && group.Messages.LastOrDefault(m => m.TextKey == definition.Id) is GroupMessage poll)
            {
                (reply.Vote == GroupReplyDefinition.VoteYes ? poll.Yes : poll.No).Add(player.Id);
            }

            int author = group.AwaitingFrom;
            group.Add(new GroupMessage(world.Date, reply.Id, player.Id));
            group.Awaiting = null;
            group.Unread = 0;
            Change(player, reply.Mood, reply.Energy);
            if (world.TryGetCharacter(author, out Character? writer) && writer.IsAlive)
            {
                ChatSystem.Apply(world, writer, player, reply);
                if (reply.Answers)
                {
                    group.Add(new GroupMessage(world.Date, reply.AnswerKey, author));
                }
            }
        }

        /// <summary>Dejar el grupo en visto (idea 37): lo leyó, no contesta, y quien escribió lo nota.</summary>
        public static void LeaveOnRead(World world, ContentDatabase content, Character player)
        {
            FamilyGroup group = Group(player);
            GroupMessageDefinition definition = AwaitingDefinition(content, group);
            group.Awaiting = null;
            group.Unread = 0;
            Ignored(world, player, group.AwaitingFrom, definition);
        }

        internal static void Ignored(World world, Character player, int authorId, GroupMessageDefinition definition)
        {
            if (definition.IfIgnored != null && world.TryGetCharacter(authorId, out Character? author) && author.IsAlive)
            {
                ChatSystem.Apply(world, author, player, definition.IfIgnored);
            }
        }

        /// <summary>Si ahora rige un fin de semana cambiado (el fijado muestra el cambio y el horario viejo tachado).</summary>
        public static bool IsSwapped(World world, FamilyGroup group) =>
            group.Pinned != null && group.SwappedOn.HasValue && world.Date.WeeksSince(group.SwappedOn.Value) < SwapWeeks;

        /// <summary>
        /// Los motivos con que hoy puede pedir cambiar el fin de semana: nada si no hay horario fijado, si alguien espera
        /// su respuesta o si ya lo pidió este mes.
        /// </summary>
        public static IReadOnlyList<GroupRequestDefinition> Requests(World world, ContentDatabase content, Character player)
        {
            FamilyGroup? group = player.Chats?.Family;
            if (group?.Pinned == null || group.Awaiting != null || !Exists(world, player)
                || (group.AskedSwapOn.HasValue && world.Date.WeeksSince(group.AskedSwapOn.Value) < SwapWeeks))
            {
                return Array.Empty<GroupRequestDefinition>();
            }

            var scope = new EventScope(world, content, player, null, readOnly: true);
            return content.GroupRequests
                .Where(r => r.CompiledConditions == null || r.CompiledConditions.Evaluate(scope).AsBool(r.Id))
                .Where(r => !r.FriendBirthday || BirthdayFriend(world, player) != null)
                .ToList();
        }

        /// <summary>El amigo que cumple años más pronto dentro de <see cref="BirthdayWeeks"/> semanas, o null.</summary>
        public static Character? BirthdayFriend(World world, Character player) =>
            RelationshipRules.WithBond(world, player, RelationshipBond.Friend)
                .Where(f => f.IsAlive)
                .Select(f => (Friend: f, Weeks: (GameDate.WeeksPerYear - (f.AgeInWeeks(world.Date) % GameDate.WeeksPerYear)) % GameDate.WeeksPerYear))
                .Where(x => x.Weeks <= BirthdayWeeks)
                .OrderBy(x => x.Weeks)
                .ThenBy(x => x.Friend.Id)
                .Select(x => x.Friend)
                .FirstOrDefault();

        /// <summary>
        /// Pide cambiar el fin de semana (idea 40). Contesta ahí mismo quien fijó el horario, según lo que siente por el
        /// jugador y hace cuánto fue el último cambio. Devuelve si aceptó.
        /// </summary>
        public static bool AskSwap(World world, ContentDatabase content, Character player, string requestId)
        {
            GroupRequestDefinition request = Requests(world, content, player).FirstOrDefault(r => r.Id == requestId)
                ?? throw new InvalidOperationException($"Ahora no se puede pedir '{requestId}'.");
            FamilyGroup group = Group(player);
            Character parent = world.GetCharacter(group.PinnedBy);
            Character? friend = request.FriendBirthday ? BirthdayFriend(world, player) : null;
            group.Add(new GroupMessage(world.Date, request.Id, player.Id) { AboutId = friend?.Id });

            Relationship feelings = RelationshipRules.Feelings(world, parent, player);
            int since = group.SwappedOn.HasValue ? world.Date.WeeksSince(group.SwappedOn.Value) : int.MaxValue;
            GroupAnswerDefinition answer = request.Answers.FirstOrDefault(a => a.Fits(feelings) && since >= a.WeeksSinceSwap)
                ?? request.Answers[request.Answers.Count - 1];
            group.Add(new GroupMessage(world.Date, answer.Id, parent.Id));
            group.AskedSwapOn = world.Date;
            ChatSystem.Apply(world, parent, player, answer);
            Change(player, answer.Mood, answer.Energy);
            if (answer.Accepts)
            {
                group.SwappedOn = world.Date;
            }

            return answer.Accepts;
        }

        private static void Change(Character player, int mood, int energy)
        {
            using IDisposable? why = player.Because(StatCause.Message);
            player.Stats.Happiness += mood;
            player.Stats.Energy += energy;
        }

        private static FamilyGroup Group(Character player) =>
            player.Chats?.Family ?? throw new InvalidOperationException("El jugador no tiene el grupo de su familia.");

        private static GroupMessageDefinition AwaitingDefinition(ContentDatabase content, FamilyGroup group) =>
            (group.Awaiting == null ? null : content.GroupMessage(group.Awaiting))
            ?? throw new InvalidOperationException("El grupo de la familia no espera respuesta.");

        private static bool AreParentsApart(Character player, Character a, Character b) =>
            player.IsChildOf(a.Id) && player.IsChildOf(b.Id) && a.PartnerId != b.Id;

        private static IEnumerable<Character> Parents(World world, Character player)
        {
            foreach (int? id in new[] { player.MotherId, player.FatherId, player.SecondParentId })
            {
                if (id.HasValue && world.TryGetCharacter(id.Value, out Character? parent) && parent.IsAlive)
                {
                    yield return parent;
                }
            }
        }

        /// <summary>La pareja que vive con ese papá o mamá, si no es también su papá o mamá.</summary>
        private static Character? StepParent(World world, Character player, Character parent) =>
            CoupleRules.LivesWithPartner(world, parent) && parent.PartnerId.HasValue && !player.IsChildOf(parent.PartnerId.Value)
                && world.TryGetCharacter(parent.PartnerId.Value, out Character? partner) && partner.IsAlive
                ? partner
                : null;
    }
}
