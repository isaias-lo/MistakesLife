using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Fase de sistemas, al empezar la semana (antes de los eventos, para que un evento vea lo
    /// que cambió al dejar a alguien en visto): Mensajito. A quien tiene la app,
    /// le escriben las personas reales de su vida (su mamá, su pareja, sus amigos, un
    /// ex) según packs/*/chats/:
    /// <list type="bullet">
    /// <item>por algo que pasó: el mensaje escucha una línea del diario del jugador
    /// ("al_anotar"), como su cumpleaños, que nació su hijo o que terminó con su pareja. El
    /// mensaje lleva la fecha de esa línea: lo anotado al final de una semana se lee al empezar
    /// la siguiente, pero el saludo de cumpleaños es del día del cumpleaños;</item>
    /// <item>porque se acordaron de él: cada semana, con su "probabilidad", si no están
    /// esperando que les contesten y no le mandaron lo mismo en el último medio año.</item>
    /// </list>
    /// Solo escribe quien siente lo que pide el mensaje (un amigo que ya no lo quiere no
    /// lo saluda para su cumpleaños). Avanzar no castiga (docs/diseno-juego.md, "Mensajes con
    /// el tiempo"): mientras el tiempo corre los mensajes quedan esperando con su fecha real, y
    /// solo si el jugador abrió la conversación y no contesta en <see cref="ReplyWeeks"/>
    /// semanas lo dejó en visto y la otra persona lo siente ("si_no_respondes"). Un mensaje
    /// que ni abrió deja de esperar respuesta a las <see cref="UnseenWeeks"/> semanas, sin enojo.
    /// </summary>
    public sealed class ChatSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.mensajito";

        /// <summary>La app que hay que tener en el celular.</summary>
        public const string AppId = "app.mensajito";

        /// <summary>Semanas que alguien espera una respuesta, desde que el jugador vio el mensaje, antes de sentirse dejado en visto.</summary>
        public const int ReplyWeeks = 2;

        /// <summary>Semanas que un mensaje sin abrir sigue esperando respuesta: después ya no espera, pero nadie se enoja (no lo vio).</summary>
        public const int UnseenWeeks = 6;

        /// <summary>Edad desde la que una persona escribe por Mensajito (un hijo, un amigo del colegio).</summary>
        public const int MinSenderAge = 12;

        /// <summary>Cuántas personas, como mucho, escriben por una misma línea del diario (las que más lo quieren).</summary>
        public const int MaxSendersPerLine = 5;

        /// <summary>Semanas en que una persona no repite el mismo mensaje "de vez en cuando".</summary>
        public const int RepeatWeeks = 26;

        private readonly ContentDatabase _content;

        public ChatSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            GameRandom random = context.RandomFor(SystemId);
            foreach (Character character in world.Characters.Where(c => c.IsAlive).OrderBy(c => c.Id))
            {
                if (character.Phone == null || !character.Phone.Has(AppId))
                {
                    if (character.Chats != null)
                    {
                        // Sin la app no llega nada; al volver a tenerla, no llega lo de antes.
                        character.Chats.JournalCursor = world.Journal.Count;
                    }

                    continue;
                }

                character.Chats ??= new ChatInbox(world.Journal.Count);
                ExpireUnanswered(world, _content, character);
                AnswerPlayer(world, _content, character);
                DeliverForJournal(world, _content, character);
                DeliverRandom(world, _content, character, random);
            }
        }

        /// <summary>
        /// El jugador contesta el mensaje que espera respuesta en su conversación con
        /// <paramref name="otherId"/>, con la respuesta número <paramref name="replyIndex"/>
        /// del mensaje. Lo que contesta cambia lo que la otra persona siente.
        /// </summary>
        public static void Reply(World world, ContentDatabase content, Character character, int otherId, int replyIndex)
        {
            Chat chat = character.Chats?.With(otherId) ?? throw new InvalidOperationException($"No hay conversación con #{otherId}.");
            ChatDefinition definition = (chat.AwaitingReply == null ? null : content.Chat(chat.AwaitingReply))
                ?? throw new InvalidOperationException($"La conversación con #{otherId} no espera respuesta.");
            if (replyIndex < 0 || replyIndex >= definition.Replies.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(replyIndex), $"El mensaje {definition.Id} no tiene respuesta número {replyIndex}.");
            }

            ChatReplyDefinition reply = definition.Replies[replyIndex];
            chat.Add(new ChatMessage(world.Date, reply.Id, fromPlayer: true));
            chat.AwaitingReply = null;
            chat.Unread = 0;
            if (world.TryGetCharacter(otherId, out Character? other) && other.IsAlive)
            {
                Apply(world, other, character, reply);
                var scope = new EventScope(world, content, character, null, readOnly: false, other);
                using (character.Because(StatCause.Message, string.Empty, string.Empty, otherId))
                {
                    foreach (Scripting.Effect effect in reply.CompiledScripts)
                    {
                        effect.Apply(scope);
                    }
                }
            }
        }

        /// <summary>
        /// Las personas que ocupan ese lugar en la vida de <paramref name="character"/>
        /// (ver <see cref="ChatDefinition.Senders"/>), vivas y con edad para escribir.
        /// </summary>
        public static IReadOnlyList<Character> PeopleAs(World world, Character character, string role) =>
            PeopleAs(world, character, role, MinSenderAge);

        /// <summary>
        /// Igual que <see cref="PeopleAs(World, Character, string)"/>, con otra edad mínima
        /// (un momento en la plaza puede ser con un amigo de 8 años, que todavía no escribe).
        /// </summary>
        public static IReadOnlyList<Character> PeopleAs(World world, Character character, string role, int minAge)
        {
            var ids = new List<int>();
            switch (role)
            {
                case "madre":
                    AddParents(world, character, ids, female: true);
                    break;
                case "padre":
                    AddParents(world, character, ids, female: false);
                    break;
                case "pareja":
                    if (character.PartnerId.HasValue)
                    {
                        ids.Add(character.PartnerId.Value);
                    }

                    break;
                case "hijo":
                    ids.AddRange(world.ChildrenOf(character.Id).Select(c => c.Id));
                    break;
                case "amigo":
                    ids.AddRange(RelationshipRules.WithBond(world, character, RelationshipBond.Friend).Select(c => c.Id));
                    break;
                case "colega":
                    ids.AddRange(RelationshipRules.WithBond(world, character, RelationshipBond.Colleague).Select(c => c.Id));
                    break;
                case "rival":
                    ids.AddRange(RelationshipRules.WithBond(world, character, RelationshipBond.Rival).Select(c => c.Id));
                    break;
                case "ex":
                    ids.AddRange(RelationshipRules.WithBond(world, character, RelationshipBond.Ex).Select(c => c.Id));
                    break;
                case "companero":
                    ids.AddRange(Education.SchoolRules.Classmates(world, character).Select(c => c.Id));
                    break;
                case "apoderado":
                    // Quien va a las reuniones del colegio: la mamá si está, si no el papá.
                    foreach (bool female in new[] { true, false })
                    {
                        var parents = new List<int>();
                        AddParents(world, character, parents, female);
                        int? alive = parents.Cast<int?>().FirstOrDefault(id => world.TryGetCharacter(id!.Value, out Character? p) && p.IsAlive);
                        if (alive.HasValue)
                        {
                            ids.Add(alive.Value);
                            break;
                        }
                    }

                    break;
                case "jefe":
                    if (Work.WorkRules.Boss(world, character) is Character boss)
                    {
                        ids.Add(boss.Id);
                    }

                    break;
                case "equipo":
                    ids.AddRange(Work.WorkRules.Colleagues(world, character).Select(c => c.Id));
                    break;
                case "hermano":
                    // Idea 33: tus hermanos, medio hermanos y hermanastros.
                    ids.AddRange(Life.SiblingRules.All(world, character).Select(c => c.Id));
                    break;
                case "socio":
                    if (Work.VentureRules.Partner(world, character) is Character partner)
                    {
                        ids.Add(partner.Id);
                    }

                    break;
                case "respondio_aviso":
                    ids.AddRange(Economy.RoommateRules.Applicants(world, character).Select(c => c.Id));
                    break;
                case "companero_casa":
                    foreach (Character roommate in Economy.HousingRules.Roommates(world, character))
                    {
                        ids.Add(roommate.Id);
                    }

                    break;
                case "vecino":
                    ids.AddRange(Economy.NeighborRules.Neighbors(world, character).Select(c => c.Id));
                    break;
                case "vecino_casa":
                    // D7b-2a-4: quien vive al lado de la casa que estás viendo y te contó lo que esconde.
                    if (Economy.HomeVisitRules.HouseNeighbor(world, character) is Character houseNeighbor)
                    {
                        ids.Add(houseNeighbor.Id);
                    }

                    break;
                case "arrendatario":
                    // D7b-3b: quien te arrienda tu casa propia.
                    if (Economy.HomeRentalRules.Tenant(world, character) is Character tenant)
                    {
                        ids.Add(tenant.Id);
                    }

                    break;
                case Economy.CopiedListingRules.VictimSender:
                    // D7b-3b-2: quien cayó con el aviso falso que copió tus fotos.
                    if (Economy.CopiedListingRules.Victim(world, character) is Character victim)
                    {
                        ids.Add(victim.Id);
                    }

                    break;
                case Economy.HomeSaleRules.BuyerSender:
                    // D7b-3c: quien compra tu casa (o te ofreció comprarla sin publicar).
                    if (Economy.HomeSaleRules.Writer(world, character) is Character buyer)
                    {
                        ids.Add(buyer.Id);
                    }

                    break;
                case Economy.HomeLoanRules.LenderSender:
                    // D7b-3d-3: quien te prestó plata para ponerte al día con el dividendo.
                    if (Economy.HomeLoanRules.Lender(world, character) is Character lender)
                    {
                        ids.Add(lender.Id);
                    }

                    break;
                case Economy.HomeForeclosureRules.CollectorSender:
                    // D7b-3d: quien te llamó de cobranza del banco por el dividendo atrasado.
                    if (Economy.HomeForeclosureRules.Collector(world, character) is Character collector)
                    {
                        ids.Add(collector.Id);
                    }

                    break;
                case Economy.HomeForeclosureRules.ReceptorSender:
                    // D7b-3d: el receptor judicial que te entregó el requerimiento del banco.
                    if (Economy.HomeForeclosureRules.Receptor(world, character) is Character receptor)
                    {
                        ids.Add(receptor.Id);
                    }

                    break;
                case "medico":
                    ids.AddRange(Health.HealthPlaceRules.Doctors(world, character).Select(c => c.Id));
                    break;
                case Health.TherapyRules.Sender:
                    // D8-4a: tu psicóloga (la de tu terapia de ahora o la última).
                    if (Health.TherapyRules.Therapist(world, character) is Character therapist)
                    {
                        ids.Add(therapist.Id);
                    }

                    break;
                case "corredor":
                    ids.AddRange(Economy.HomeVisitRules.Agents(world, character).Select(c => c.Id));
                    break;
                case "fuera_testamento":
                    // Tu testamento, boceto D: quien heredó contigo y recibió menos porque el testamento te eligió.
                    ids.AddRange(Economy.WillRules.LeftOut(world, character).Select(c => c.Id));
                    break;
                case "coheredero":
                    // Herencia F2c-3: quien heredó contigo la casa que todavía no deciden.
                    ids.AddRange(Economy.InheritedHomeRules.CoHeirs(world, character).Select(c => c.Id));
                    break;
                case "entrevistador":
                    if (Economy.JobMeetingRules.Interviewer(world, character) is Character interviewer)
                    {
                        ids.Add(interviewer.Id);
                    }

                    break;
                case "presidencia_junta":
                    // Mercado 4b: quien preside el directorio de la empresa a cuya junta fuiste en persona.
                    // 4c: o el de la empresa donde compites por la gerencia general.
                    Character? president = Economy.StockMeetingRules.InPersonMoment(world, character) == null ? Economy.ManagerSuccessionRules.Chair(world, character) : null;
                    if ((president ?? Economy.StockMeetingRules.Chair(world, character)) is Character chair)
                    {
                        ids.Add(chair.Id);
                    }

                    break;
                case Economy.StockTipRules.Sender:
                    ids.AddRange(Economy.StockTipRules.Tippers(world, character).Select(c => c.Id));
                    break;
                case "flechazo":
                    ids.AddRange(FlechazoRules.DatePeople(world, character).Select(c => c.Id));
                    break;
                case "dato_gano":
                    // Tanda 3 de cartas: quien te pasó un dato de adentro con el que ganaste plata (lo que la bolsa aún recuerda).
                    {
                        Economy.StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
                        if (market != null)
                        {
                            ids.AddRange(market.Tips.Where(t => t.ToId == character.Id && t.Inside && t.Gain > 0).Select(t => t.FromId).Distinct());
                        }
                    }

                    break;
                case "match_flechazo":
                    // Tanda 3 de cartas: los matches de Flechazo con quien conversas y todavía no conoces en persona.
                    if (character.Flechazo != null)
                    {
                        ids.AddRange(character.Flechazo.Matches.Where(m => m.Stage == FlechazoMatchStage.Talking).Select(m => m.PersonId));
                    }

                    break;
                case "profe":
                    if (Education.SchoolRules.Teacher(world, character) is Character teacher)
                    {
                        ids.Add(teacher.Id);
                    }

                    break;
                default:
                    throw new ArgumentException($"'{role}' no es alguien que escribe ({string.Join(", ", ChatDefinition.Senders)}).", nameof(role));
            }

            var people = new List<Character>();
            foreach (int id in ids.Distinct())
            {
                if (id != character.Id && world.TryGetCharacter(id, out Character? person) && person.IsAlive && person.AgeInYears(world.Date) >= minAge)
                {
                    people.Add(person);
                }
            }

            return people;
        }

        private static void AddParents(World world, Character character, List<int> ids, bool female)
        {
            if (female && character.MotherId.HasValue)
            {
                ids.Add(character.MotherId.Value);
            }

            if (!female && character.FatherId.HasValue)
            {
                ids.Add(character.FatherId.Value);
            }

            // Si tiene dos mamás o dos papás, el segundo escribe como lo que es.
            if (character.SecondParentId.HasValue && world.TryGetCharacter(character.SecondParentId.Value, out Character? second)
                && (second.Sex == Sex.Female) == female)
            {
                ids.Add(second.Id);
            }
        }

        /// <summary>Quienes escribirían este mensaje ahora: los que ocupan su lugar y sienten lo que pide, los que más lo quieren primero.</summary>
        private static IReadOnlyList<Character> Writers(World world, ContentDatabase content, Character character, ChatDefinition definition)
        {
            if (definition.CompiledConditions != null
                && !definition.CompiledConditions.Evaluate(new EventScope(world, content, character, null, readOnly: true)).AsBool(definition.Id))
            {
                return Array.Empty<Character>();
            }

            return PeopleAs(world, character, definition.From)
                .Where(p => definition.CompiledPersonConditions == null
                    || definition.CompiledPersonConditions.Evaluate(new EventScope(world, content, character, null, readOnly: true, p)).AsBool(definition.Id))
                .Where(p => !definition.MaxPerPerson.HasValue || TimesSent(character.Chats?.With(p.Id), definition.Id) < definition.MaxPerPerson.Value)
                .Select(p => (Person: p, Feelings: RelationshipRules.Feelings(world, p, character)))
                .Where(x => x.Person.AgeInYears(world.Date) >= definition.MinAge && x.Person.AgeInYears(world.Date) <= definition.MaxAge)
                .Where(x => x.Feelings.Affection >= definition.MinAffection && x.Feelings.Affection <= definition.MaxAffection
                    && x.Feelings.Resentment >= definition.MinResentment && x.Feelings.Resentment <= definition.MaxResentment)
                .OrderByDescending(x => x.Feelings.Affection)
                .ThenBy(x => x.Person.Id)
                .Select(x => x.Person)
                .ToList();
        }

        private static void Send(Time.GameDate date, Character character, Character writer, ChatDefinition definition)
        {
            character.Chats!.Receive(writer.Id, date, definition.Id, expectsReply: definition.Replies.Count > 0);
            if (definition.MaxPerPerson.HasValue)
            {
                character.Chats.With(writer.Id)!.CountLimited(definition.Id);
            }
        }

        /// <summary>Los mensajes que nadie contestó a tiempo: la otra persona se siente dejada en visto.</summary>
        private static void ExpireUnanswered(World world, ContentDatabase content, Character character)
        {
            foreach (Chat chat in character.Chats!.Chats)
            {
                bool seen = chat.Unread == 0;
                int patience = seen ? ReplyWeeks : UnseenWeeks;
                if (chat.AwaitingReply == null || world.Date.WeeksSince(chat.AwaitingSince) < patience)
                {
                    continue;
                }

                ChatDefinition? definition = content.Chat(chat.AwaitingReply);
                chat.AwaitingReply = null;
                if (seen && definition?.IfIgnored != null && world.TryGetCharacter(chat.OtherId, out Character? other) && other.IsAlive)
                {
                    Apply(world, other, character, definition.IfIgnored);
                }
            }
        }

        /// <summary>Los mensajes por lo que el jugador anotó en su diario desde la última vez.</summary>
        private static void DeliverForJournal(World world, ContentDatabase content, Character character)
        {
            ChatInbox inbox = character.Chats!;
            IReadOnlyList<JournalEntry> journal = world.Journal;
            for (int i = Math.Min(inbox.JournalCursor, journal.Count); i < journal.Count; i++)
            {
                JournalEntry entry = journal[i];
                if (entry.CharacterId != character.Id)
                {
                    continue;
                }

                foreach (ChatDefinition definition in content.ChatsForJournal(entry.TextKey))
                {
                    foreach (Character writer in Writers(world, content, character, definition).Take(MaxSendersPerLine))
                    {
                        Send(entry.Date, character, writer, definition);
                    }
                }
            }

            inbox.JournalCursor = journal.Count;
        }

        /// <summary>
        /// Los que se acordaron del jugador esta semana: cada persona escribe como mucho
        /// un mensaje "de vez en cuando" por semana, y no si espera que le contesten.
        /// </summary>
        private static void DeliverRandom(World world, ContentDatabase content, Character character, GameRandom random)
        {
            var candidates = new Dictionary<int, List<ChatDefinition>>();
            var writers = new Dictionary<int, Character>();
            foreach (ChatDefinition definition in content.RandomChats)
            {
                foreach (Character writer in Writers(world, content, character, definition))
                {
                    Chat? chat = character.Chats!.With(writer.Id);
                    if (chat?.AwaitingReply != null || chat?.PlayerWrote != null || SentRecently(world, chat, definition.Id))
                    {
                        continue;
                    }

                    if (random.Chance(definition.Chance!.Value))
                    {
                        if (!candidates.TryGetValue(writer.Id, out List<ChatDefinition>? list))
                        {
                            list = new List<ChatDefinition>();
                            candidates.Add(writer.Id, list);
                            writers.Add(writer.Id, writer);
                        }

                        list.Add(definition);
                    }
                }
            }

            foreach (KeyValuePair<int, List<ChatDefinition>> pair in candidates.OrderBy(p => p.Key))
            {
                Send(world.Date, character, writers[pair.Key], random.Pick(pair.Value));
            }
        }

        /// <summary>
        /// Las personas a las que el jugador puede escribirle: las que ocupan algún lugar en su
        /// vida (<see cref="ChatDefinition.Senders"/>), vivas y con edad para tener Mensajito.
        /// </summary>
        public static IReadOnlyList<Character> Contacts(World world, Character character)
        {
            var people = new List<Character>();
            foreach (string role in ChatDefinition.Senders)
            {
                foreach (Character person in PeopleAs(world, character, role))
                {
                    if (!people.Contains(person))
                    {
                        people.Add(person);
                    }
                }
            }

            return people;
        }

        /// <summary>
        /// Lo que el jugador le puede escribir ahora a <paramref name="other"/>: nada si no tiene la
        /// app, si esa persona le escribió algo que aún no contesta (primero se contesta) o si ya le
        /// escribió y espera respuesta; si no, lo de packs/*/escribir/ para el lugar que ocupa y lo
        /// que siente, sin repetir lo que le escribió en el último medio año.
        /// </summary>
        public static IReadOnlyList<ChatOpenerDefinition> OpenersFor(World world, ContentDatabase content, Character character, Character other)
        {
            if (character.Phone == null || !character.Phone.Has(AppId) || !other.IsAlive)
            {
                return Array.Empty<ChatOpenerDefinition>();
            }

            Chat? chat = character.Chats?.With(other.Id);
            if (chat?.AwaitingReply != null || chat?.PlayerWrote != null || WroteThisWeek(world, content, chat))
            {
                return Array.Empty<ChatOpenerDefinition>();
            }

            Relationship feelings = RelationshipRules.Feelings(world, other, character);
            int age = other.AgeInYears(world.Date);
            var scope = new EventScope(world, content, character, null, readOnly: true);
            var openers = new List<ChatOpenerDefinition>();
            foreach (ChatOpenerDefinition opener in content.ChatOpeners)
            {
                if (age < opener.MinAge || age > opener.MaxAge
                    || feelings.Affection < opener.MinAffection || feelings.Affection > opener.MaxAffection
                    || feelings.Resentment < opener.MinResentment || feelings.Resentment > opener.MaxResentment
                    || !PeopleAs(world, character, opener.To).Contains(other)
                    || (chat != null && chat.Messages.Any(m => m.FromPlayer && m.TextKey == opener.Id && world.Date.WeeksSince(m.Date) < RepeatWeeks))
                    || (opener.CompiledConditions != null && !opener.CompiledConditions.Evaluate(scope).AsBool(opener.Id)))
                {
                    continue;
                }

                openers.Add(opener);
            }

            return openers;
        }

        /// <summary>
        /// El jugador le escribe primero a <paramref name="otherId"/> (uno de <see cref="OpenersFor"/>).
        /// Con el tiempo parado el chat es en vivo: la otra persona contesta al tiro, según lo que
        /// siente, o lo deja en visto. A una misma persona se le escribe primero una vez por semana.
        /// </summary>
        public static void Write(World world, ContentDatabase content, Character character, int otherId, string openerId)
        {
            Character other = world.TryGetCharacter(otherId, out Character? found) ? found : throw new InvalidOperationException($"No existe #{otherId}.");
            if (!OpenersFor(world, content, character, other).Any(o => o.Id == openerId))
            {
                throw new InvalidOperationException($"Ahora no se le puede escribir '{openerId}' a #{otherId}.");
            }

            character.Chats ??= new ChatInbox(world.Journal.Count);
            Chat chat = character.Chats.Open(otherId);
            chat.Add(new ChatMessage(world.Date, openerId, fromPlayer: true));
            chat.Unread = 0;
            chat.PlayerWroteOn = world.Date;
            Answer(world, content, character, chat, openerId, unread: false);
        }

        /// <summary>
        /// Lo que quedó escrito sin respuesta en una partida guardada antes de que el chat fuera en
        /// vivo: la otra persona contesta (o lo deja en visto) en la siguiente semana que avanza.
        /// </summary>
        private static void AnswerPlayer(World world, ContentDatabase content, Character character)
        {
            foreach (Chat chat in character.Chats!.Chats)
            {
                if (chat.PlayerWrote == null)
                {
                    continue;
                }

                string openerId = chat.PlayerWrote;
                chat.PlayerWrote = null;
                Answer(world, content, character, chat, openerId, unread: true);
            }
        }

        /// <summary>
        /// La otra persona contesta lo que el jugador le escribió primero, según lo que siente por
        /// él, o lo deja en visto si ninguna respuesta calza con eso.
        /// </summary>
        private static void Answer(World world, ContentDatabase content, Character character, Chat chat, string openerId, bool unread)
        {
            ChatOpenerDefinition? opener = content.ChatOpener(openerId);
            if (opener == null || !world.TryGetCharacter(chat.OtherId, out Character? other) || !other.IsAlive)
            {
                return;
            }

            ChatAnswerDefinition? answer = opener.Answers.FirstOrDefault(a => a.Fits(RelationshipRules.Feelings(world, other, character)));
            if (answer == null)
            {
                // Ninguna respuesta calza con lo que siente: lo deja en visto.
                return;
            }

            chat.Add(new ChatMessage(world.Date, answer.Id, fromPlayer: false));
            if (unread)
            {
                chat.Unread++;
            }

            Apply(world, other, character, answer);
        }

        /// <summary>Si el jugador ya le escribió primero esta semana (contestara o no).</summary>
        private static bool WroteThisWeek(World world, ContentDatabase content, Chat? chat) =>
            chat != null && chat.Messages.Any(m => m.FromPlayer && m.Date.TotalWeeks == world.Date.TotalWeeks && content.ChatOpener(m.TextKey) != null);

        private static int TimesSent(Chat? chat, string chatId) =>
            chat != null && chat.LimitedSent.TryGetValue(chatId, out int sent) ? sent : 0;

        private static bool SentRecently(World world, Chat? chat, string chatId) =>
            chat != null && chat.Messages.Any(m => !m.FromPlayer && m.TextKey == chatId && world.Date.WeeksSince(m.Date) < RepeatWeeks);

        /// <summary>Cambia lo que <paramref name="writer"/> siente por <paramref name="character"/>.</summary>
        internal static void Apply(World world, Character writer, Character character, ChatFeelingsDefinition change)
        {
            if (change.Affection == 0 && change.Trust == 0 && change.Respect == 0 && change.Resentment == 0)
            {
                return;
            }

            Relationship feelings = RelationshipRules.Edit(world, writer, character);
            feelings.Affection += change.Affection;
            feelings.Trust += change.Trust;
            feelings.Respect += change.Respect;
            feelings.Resentment += change.Resentment;
        }
    }
}
