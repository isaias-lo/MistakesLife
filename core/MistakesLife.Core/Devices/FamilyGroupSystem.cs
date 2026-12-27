using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Fase de sistemas: lo que llega al grupo "Familia" del jugador (packs/*/grupo/). Como mucho un mensaje que pide
    /// respuesta cada <see cref="WeeksBetween"/> semanas, y ninguno mientras alguien espera la suya: el grupo da vida, no
    /// trabajo. Avanzar no castiga, igual que en <see cref="ChatSystem"/>: solo se siente dejado en visto quien sabe que
    /// el jugador abrió el grupo.
    /// </summary>
    public sealed class FamilyGroupSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.grupo_familia";

        /// <summary>Semanas, como mínimo, entre dos mensajes del grupo que piden respuesta.</summary>
        public const int WeeksBetween = 5;

        /// <summary>Semanas en que un mismo mensaje no se repite (dos años, para que el grupo siempre traiga algo distinto).</summary>
        public const int RepeatWeeks = 2 * GameDate.WeeksPerYear;

        private readonly ContentDatabase _content;

        public FamilyGroupSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || player.Chats == null)
            {
                return;
            }

            if (!FamilyGroupRules.Exists(world, player))
            {
                if (player.Chats.Family is FamilyGroup quiet)
                {
                    // Sin la app o sin familia para un grupo no llega nada, ni llega después lo de antes.
                    quiet.Awaiting = null;
                    quiet.Pinned = null;
                    quiet.JournalCursor = world.Journal.Count;
                }

                return;
            }

            FamilyGroup group = player.Chats.Family ??= new FamilyGroup(world.Journal.Count);
            Expire(world, player, group);
            SendPhotos(world, group);
            UpdatePinned(world, player, group);
            bool arrived = SendForJournal(world, player, group);
            if (!arrived)
            {
                SendRandom(world, player, group, context.RandomFor(SystemId));
            }
        }

        /// <summary>El mensaje que nadie contestó a tiempo deja de esperar; si el jugador lo leyó, quien escribió lo nota.</summary>
        private void Expire(World world, Character player, FamilyGroup group)
        {
            if (group.Awaiting == null)
            {
                return;
            }

            bool gone = FamilyGroupRules.Members(world, player).All(m => m.Id != group.AwaitingFrom);
            bool seen = group.AwaitingSeen;
            if (!gone && world.Date.WeeksSince(group.AwaitingSince) < (seen ? ChatSystem.ReplyWeeks : ChatSystem.UnseenWeeks))
            {
                return;
            }

            GroupMessageDefinition? definition = _content.GroupMessage(group.Awaiting);
            group.Awaiting = null;
            if (!gone && seen && definition != null)
            {
                FamilyGroupRules.Ignored(world, player, group.AwaitingFrom, definition);
            }
        }

        /// <summary>La foto de los que fueron (idea 36), cuando la encuesta ya no espera el voto del jugador.</summary>
        private void SendPhotos(World world, FamilyGroup group)
        {
            foreach (GroupMessage poll in group.Messages.Where(m => m.PhotoDue).ToList())
            {
                if (group.Awaiting == poll.TextKey || poll.Date == world.Date)
                {
                    continue;
                }

                poll.PhotoDue = false;
                List<int> there = poll.Yes.Where(id => world.TryGetCharacter(id, out Character? p) && p.IsAlive).ToList();
                if (there.Count >= 2 && there.Contains(poll.AuthorId) && _content.GroupMessage(poll.TextKey) is GroupMessageDefinition definition)
                {
                    var photo = new GroupMessage(world.Date, definition.PhotoKey, poll.AuthorId);
                    photo.PhotoIds.AddRange(there);
                    group.Add(photo);
                    group.Unread++;
                }
            }
        }

        /// <summary>El mensaje fijado (idea 38): se manda cuando empieza a cumplirse y se saca cuando deja de cumplirse.</summary>
        private void UpdatePinned(World world, Character player, FamilyGroup group)
        {
            foreach (GroupMessageDefinition definition in _content.GroupMessages.Where(m => m.Pinned))
            {
                Character? author = Writers(world, player, definition).FirstOrDefault();
                if (author == null)
                {
                    continue;
                }

                if (group.Pinned != definition.Id || group.PinnedBy != author.Id)
                {
                    group.Pinned = definition.Id;
                    group.PinnedBy = author.Id;
                    group.SwappedOn = null;
                    group.Add(new GroupMessage(world.Date, definition.Id, author.Id));
                    group.CountSent(definition.Id, world.Date);
                    group.Unread++;
                }

                return;
            }

            group.Pinned = null;
        }

        /// <summary>Lo que escriben por algo que el jugador anotó en su diario. Devuelve si llegó algo.</summary>
        private bool SendForJournal(World world, Character player, FamilyGroup group)
        {
            bool sent = false;
            for (int i = Math.Min(group.JournalCursor, world.Journal.Count); i < world.Journal.Count; i++)
            {
                JournalEntry entry = world.Journal[i];
                if (sent || group.Awaiting != null || entry.CharacterId != player.Id)
                {
                    continue;
                }

                foreach (GroupMessageDefinition definition in _content.GroupMessages.Where(m => m.OnJournal.Contains(entry.TextKey) && CanSend(world, group, m)))
                {
                    if (Writers(world, player, definition).FirstOrDefault() is Character author)
                    {
                        Send(world, player, group, author, definition);
                        sent = true;
                        break;
                    }
                }
            }

            group.JournalCursor = world.Journal.Count;
            return sent;
        }

        private void SendRandom(World world, Character player, FamilyGroup group, GameRandom random)
        {
            if (group.Awaiting != null || (group.LastAsked.HasValue && world.Date.WeeksSince(group.LastAsked.Value) < WeeksBetween))
            {
                return;
            }

            var options = new List<(Character Author, GroupMessageDefinition Definition)>();
            foreach (GroupMessageDefinition definition in _content.GroupMessages.Where(m => m.Chance.HasValue && CanSend(world, group, m)))
            {
                IReadOnlyList<Character> writers = Writers(world, player, definition);
                if (writers.Count > 0 && random.Chance(definition.Chance!.Value))
                {
                    options.Add((random.Pick(writers), definition));
                }
            }

            if (options.Count > 0)
            {
                (Character author, GroupMessageDefinition definition) = random.Pick(options);
                Send(world, player, group, author, definition);
            }
        }

        /// <summary>Un mismo mensaje no se repite antes de dos años, ni más de sus "veces".</summary>
        private static bool CanSend(World world, FamilyGroup group, GroupMessageDefinition definition) =>
            !group.Sent.TryGetValue(definition.Id, out GroupSent? sent)
            || (world.Date.TotalWeeks - sent.LastWeek >= RepeatWeeks && (!definition.MaxTimes.HasValue || sent.Times < definition.MaxTimes.Value));

        private static void Send(World world, Character player, FamilyGroup group, Character author, GroupMessageDefinition definition)
        {
            var message = new GroupMessage(world.Date, definition.Id, author.Id) { PhotoDue = definition.PhotoAfter };
            if (definition.Poll)
            {
                FamilyGroupRules.Vote(world, player, author, message);
            }

            group.Add(message);
            group.CountSent(definition.Id, world.Date);
            group.Unread++;
            if (definition.Replies.Count > 0)
            {
                group.Awaiting = definition.Id;
                group.AwaitingFrom = author.Id;
                group.AwaitingSince = world.Date;
                group.AwaitingSeen = false;
                group.LastAsked = world.Date;
            }
        }

        private IReadOnlyList<Character> Writers(World world, Character player, GroupMessageDefinition definition)
        {
            if (definition.CompiledConditions != null
                && !definition.CompiledConditions.Evaluate(new EventScope(world, _content, player, null, readOnly: true)).AsBool(definition.Id))
            {
                return Array.Empty<Character>();
            }

            return FamilyGroupRules.MembersAs(world, player, definition.From)
                .Where(p => definition.CompiledPersonConditions == null
                    || definition.CompiledPersonConditions.Evaluate(new EventScope(world, _content, player, null, readOnly: true, p)).AsBool(definition.Id))
                .ToList();
        }
    }
}
