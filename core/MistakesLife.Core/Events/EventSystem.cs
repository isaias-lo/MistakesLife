using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// Fase de eventos del ciclo semanal. Primero convierte en escena las semillas
    /// que despertaron; si no hay, prueba los eventos con probabilidad anual
    /// (cada uno con su propia oportunidad) y luego, con cierta probabilidad,
    /// elige un evento al azar según sus condiciones y su peso. Un día clave detiene el tiempo.
    /// Mientras el jugador tenga un evento sin responder, no ocurren otros.
    /// </summary>
    public sealed class EventSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.eventos";

        public EventSystem(ContentDatabase content)
            : this(content, new EventRules())
        {
        }

        public EventSystem(ContentDatabase content, EventRules rules)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public ContentDatabase Content { get; }

        public EventRules Rules { get; }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Events;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            DropStaleCards(world);

            // Sin juntar momentos, mientras el jugador tenga uno sin responder no pasan otros. Al
            // juntarlos para el cierre del período, siguen llegando hasta MaxHeldMoments.
            int waiting = world.PendingEvents.Count(p => p.CharacterId == player.Id);
            if (!player.IsAlive || (waiting > 0 && !context.HoldsMoments) || waiting >= MaxHeldMoments)
            {
                return;
            }

            GameRandom random = context.RandomFor(Id);

            foreach (Seed seed in world.Seeds.Awake.Where(s => s.OwnerId == player.Id).ToList())
            {
                // La semilla que ya despertó un momento que espera no despierta otro.
                if (world.PendingEvents.Any(p => p.SeedId == seed.Id))
                {
                    continue;
                }

                // Con "con": "testigo", el evento pasa con quien vio lo que hiciste: su nombre
                // sale en la escena y en Tu gente, en vez de "un amigo". Como cualquier evento,
                // respeta su "unico", sus "veces_maximas" y su enfriamiento.
                Character? witness = OldestLivingWitness(world, seed);
                var scope = new EventScope(world, Content, player, seed, readOnly: true);
                var witnessScope = new EventScope(world, Content, player, seed, readOnly: true, witness);
                List<EventDefinition> candidates = Content.Events
                    .Where(e => e.SeedType == seed.TypeId && CanRepeat(world, e, player))
                    .Where(e => e.With != EventDefinition.WitnessRole
                        ? Passes(e, scope)
                        : witness != null && Passes(e, witnessScope)
                            && !(e.PerPerson && e.MaxTimes.HasValue && world.TimesHappened(e.Id, player.Id, witness.Id) >= e.MaxTimes.Value))
                    .ToList();
                if (candidates.Count > 0)
                {
                    EventDefinition picked = PickWeighted(candidates, random);
                    Occur(world, context, picked, player, seed, picked.With == EventDefinition.WitnessRole ? witness : null);
                    return;
                }
            }

            // Momentos con fecha (un cumpleaños, Navidad, el primer día de clases) y
            // momentos que nacen de tu horario (la plaza con tu amigo, la once con tu mamá).
            // Su propio azar, para no cambiar el de los demás eventos.
            if (TryScheduledMoment(world, context, player, context.RandomFor(Id + ".momentos")))
            {
                return;
            }

            // Eventos con probabilidad anual: cada uno tiene su propia oportunidad cada semana.
            foreach (EventDefinition ev in Content.Events.Where(e => e.AnnualProbability.HasValue && !e.IsScheduled))
            {
                // Con "probabilidad_por", la probabilidad depende de dónde vive o cómo está (la tasa real de su comuna).
                double weekly = ev.CompiledProbabilityFactor == null
                    ? ev.WeeklyProbability
                    : ev.WeeklyProbabilityTimes(ev.CompiledProbabilityFactor
                        .Evaluate(new EventScope(world, Content, player, null, readOnly: true))
                        .AsNumber("probabilidad_por de " + ev.Id));
                bool happens = ev.With == null
                    ? CanHappen(world, ev, player, new EventScope(world, Content, player, null, readOnly: true)) && random.Chance(weekly)
                    // El momento de otro país no gasta azar: así agregar uno a Argentina no cambia las vidas de Chile.
                    : InCountry(ev, player) && CanRepeat(world, ev, player) && random.Chance(weekly) && TryOccur(world, context, ev, player, random);
                if (happens)
                {
                    if (ev.With == null)
                    {
                        Occur(world, context, ev, player, null, null);
                    }

                    return;
                }
            }

            if (!random.Chance(Rules.WeeklyRandomEventChance))
            {
                return;
            }

            var randomScope = new EventScope(world, Content, player, null, readOnly: true);
            List<EventDefinition> pool = Content.Events
                .Where(e => e.SeedType == null && !e.AnnualProbability.HasValue && !e.IsScheduled && !e.FollowsAnother
                    && (e.With == null ? CanHappen(world, e, player, randomScope) : CanRepeat(world, e, player)))
                .ToList();
            while (pool.Count > 0)
            {
                EventDefinition picked = PickWeighted(pool, random);
                if (TryOccur(world, context, picked, player, random))
                {
                    return;
                }

                pool.Remove(picked);
            }
        }

        /// <summary>
        /// Los momentos que el jugador puede pedir ahora (los "a_pedido" cuyas condiciones cumple,
        /// con alguien que los cumpla si piden persona, y que no estén en su enfriamiento).
        /// </summary>
        public IReadOnlyList<EventDefinition> Requestable(World world)
        {
            Character player = world.Player;
            if (!player.IsAlive || world.PendingEvents.Any(p => p.CharacterId == player.Id))
            {
                return Array.Empty<EventDefinition>();
            }

            return Content.Events
                .Where(e => e.OnRequest != null && CanRequest(world, e, player))
                .OrderBy(e => e.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// El jugador pide un momento (un botón): si se puede, pasa ahora mismo y queda
        /// pendiente para que elija. Devuelve si pasó.
        /// </summary>
        public bool Request(World world, string eventId)
        {
            EventDefinition? ev = Content.Events.FirstOrDefault(e => e.Id == eventId && e.OnRequest != null);
            Character player = world.Player;
            if (ev == null || !player.IsAlive || world.PendingEvents.Any(p => p.CharacterId == player.Id) || !CanRequest(world, ev, player))
            {
                return false;
            }

            GameRandom random = world.Random.Fork("pedido." + ev.Id + "." + world.Date.TotalWeeks);
            return TryOccur(world, null, ev, player, random);
        }

        /// <summary>
        /// El núcleo abre un momento ahora mismo, sin esperar la semana, si se cumplen sus
        /// condiciones (y si es con alguien, con quien calce): lo usan las llamadas del celular
        /// (D15-3e) y la entrevista en la oficina (D15-3f), que se viven con el tiempo parado (la
        /// llamada que devuelves, la oferta en la misma llamada o en la misma sala). Devuelve si pasó.
        /// </summary>
        public bool StartNow(World world, string eventId) => StartNow(world, eventId, false);

        /// <summary>
        /// Como <see cref="StartNow(World, string)"/>. Con <paramref name="beforeOthers"/> pasa aunque
        /// esperen otros momentos juntados del período, y queda primero: la llamada que sigue en el
        /// mismo minuto se vive antes que el resto.
        /// </summary>
        public bool StartNow(World world, string eventId, bool beforeOthers)
        {
            EventDefinition? ev = Content.Events.FirstOrDefault(e => e.Id == eventId);
            Character player = world.Player;
            if (ev == null || !player.IsAlive || (!beforeOthers && world.PendingEvents.Any(p => p.CharacterId == player.Id)))
            {
                return false;
            }

            int before = world.PendingEvents.Count;
            GameRandom random = world.Random.Fork("ahora." + ev.Id + "." + world.Date.TotalWeeks);
            bool happened = TryOccur(world, null, ev, player, random);
            if (happened && beforeOthers && world.PendingEvents.Count > before)
            {
                PendingEvent added = world.PendingEvents[world.PendingEvents.Count - 1];
                world.OrderPendingEvents(new[] { added });
            }

            return happened;
        }

        /// <summary>
        /// Los momentos que el jugador puede pedir ahora con esa persona (los "a_pedido" con
        /// `con` en los que esa persona calza), para los botones de su ficha.
        /// </summary>
        public IReadOnlyList<EventDefinition> RequestableWith(World world, int personId)
        {
            Character player = world.Player;
            if (!player.IsAlive || world.PendingEvents.Any(p => p.CharacterId == player.Id)
                || !world.TryGetCharacter(personId, out Character? person) || !person.IsAlive)
            {
                return Array.Empty<EventDefinition>();
            }

            return Content.Events
                .Where(e => e.OnRequest != null && e.With != null && CanRequestWith(world, e, player, person))
                .OrderBy(e => e.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>El jugador pide un momento con esa persona (un botón de su ficha). Devuelve si pasó.</summary>
        public bool Request(World world, string eventId, int personId)
        {
            EventDefinition? ev = Content.Events.FirstOrDefault(e => e.Id == eventId && e.OnRequest != null && e.With != null);
            Character player = world.Player;
            if (ev == null || !player.IsAlive || world.PendingEvents.Any(p => p.CharacterId == player.Id)
                || !world.TryGetCharacter(personId, out Character? person) || !CanRequestWith(world, ev, player, person))
            {
                return false;
            }

            Occur(world, null, ev, player, null, person);
            return true;
        }

        private bool CanRequestWith(World world, EventDefinition ev, Character player, Character person) =>
            CanRepeat(world, ev, player)
            && PeopleFor(world, player, ev.With!).Any(p => p.Id == person.Id)
            && Passes(ev, new EventScope(world, Content, player, null, readOnly: true, person));

        private bool CanRequest(World world, EventDefinition ev, Character player)
        {
            if (ev.With == null)
            {
                return CanHappen(world, ev, player, new EventScope(world, Content, player, null, readOnly: true));
            }

            return CanRepeat(world, ev, player)
                && PeopleFor(world, player, ev.With)
                    .Any(p => Passes(ev, new EventScope(world, Content, player, null, readOnly: true, p)));
        }

        /// <summary>
        /// Prueba los momentos con fecha que caen esta semana y los que nacen del horario.
        /// Devuelve true si ocurrió uno.
        /// </summary>
        private bool TryScheduledMoment(World world, WeekContext context, Character player, GameRandom random)
        {
            foreach (EventDefinition ev in Content.Events.Where(e => e.Date != null))
            {
                // La hora médica, la visita a una casa y la entrevista en la oficina pasan cada vez que las pides, y el rechazo de la licencia cada vez que te la rechazan; los demás, una vez al año.
                if (!IsDateThisWeek(world, ev, player) || (!ev.OnPlayerDate && HappenedThisYear(world, ev, player)))
                {
                    continue;
                }

                if (ev.AnnualProbability.HasValue && !random.Chance(ev.AnnualProbability.Value))
                {
                    continue;
                }

                if (TryOccur(world, context, ev, player, random))
                {
                    return true;
                }
            }

            Routine? routine = player.Routine;
            if (routine == null)
            {
                return false;
            }

            foreach (EventDefinition ev in Content.Events.Where(e => e.Activity != null))
            {
                int times = routine.Count(ev.Activity!);
                if (times == 0)
                {
                    continue;
                }

                // Hacerla varias veces por semana: cada vez es una oportunidad.
                double chance = 1.0 - Math.Pow(1.0 - ev.WeeklyProbability, times);
                if (random.Chance(chance) && TryOccur(world, context, ev, player, random))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsDateThisWeek(World world, EventDefinition ev, Character player) =>
            ev.FixedDayOfYear.HasValue && world.Date.ContainsDayOfYear(ev.FixedDayOfYear.Value) || ev.OnBirthday
            || (ev.OnAppointment && Health.HealthPlaceRules.IsDue(world, player))
            || (ev.OnSickLeaveRejected && Health.SickLeaveRules.CanAppeal(player))
            || (ev.OnDisabilityStep && Health.DisabilityRules.IsDue(player))
            || (ev.OnForeclosureStep && Economy.HomeForeclosureRules.IsDue(world, player))
            || (ev.OnNightStep && Night.NightRules.IsDue(player))
            || (ev.OnHouseVisit && Economy.HomeVisitRules.IsDue(world, player))
            || (ev.OnMortgageAnswer && Economy.MortgageRules.IsDue(player))
            || (ev.OnPaperwork && Economy.PaperworkRules.IsDue(world, player))
            || (ev.OnJobMeeting && Economy.JobMeetingRules.IsDue(world, player))
            || (ev.OnFlechazoDate && FlechazoRules.IsDue(world, player))
            || (ev.OnWillSigning && Economy.WillRules.IsDue(world, player))
            || (ev.OnPregnancyStep && Health.FertilityRules.IsDue(world, Content, player))
            || (ev.OnTreatmentStep && Health.FertilityTreatmentRules.Step(player).Length > 0)
            || (ev.OnStockCrash && Economy.StockMarketRules.CrashedNow(world, player))
            || (ev.OnStockEmployerEvent && Economy.StockMarketRules.EmployerEventNow(world, player) != null)
            || (ev.OnStockMeeting && Economy.StockMeetingRules.InPersonNow(world, player) != null)
            || (ev.OnBoardInterview && Economy.ManagerSuccessionRules.InterviewNow(world, player) != null);

        private static bool HappenedThisYear(World world, EventDefinition ev, Character player) =>
            world.EventHistory.Any(r => r.EventId == ev.Id && r.CharacterId == player.Id && world.Date.WeeksSince(r.Date) < GameDate.WeeksPerYear);

        /// <summary>El testigo vivo más antiguo de la semilla (el primero que vio lo que pasó), o nadie.</summary>
        private static Character? OldestLivingWitness(World world, Seed seed)
        {
            foreach (int witnessId in seed.Witnesses.OrderBy(w => w))
            {
                if (world.TryGetCharacter(witnessId, out Character? witness) && witness.IsAlive)
                {
                    return witness;
                }
            }

            return null;
        }

        /// <summary>
        /// Ocurre el evento si se cumplen sus condiciones. Si pasa con alguien, primero se
        /// elige a esa persona (en un cumpleaños, alguien que esté de cumpleaños esta semana).
        /// </summary>
        private bool TryOccur(World world, WeekContext? context, EventDefinition ev, Character player, GameRandom random)
        {
            if (ev.With == null)
            {
                var scope = new EventScope(world, Content, player, null, readOnly: true);
                if (!CanHappen(world, ev, player, scope))
                {
                    return false;
                }

                Occur(world, context, ev, player, null, null);
                return true;
            }

            if (!CanRepeat(world, ev, player))
            {
                return false;
            }

            if (EventDefinition.IsNewPersonRole(ev.With))
            {
                // Conoces a alguien nuevo: primero se revisa si puede pasar y después nace la persona.
                Character? partner = player.PartnerId.HasValue && world.TryGetCharacter(player.PartnerId.Value, out Character? found) && found.IsAlive ? found : null;
                bool ofPartner = ev.With == EventDefinition.NewPersonOfPartnerRole;
                if ((ofPartner && (partner == null || partner.Residence == null)) || !Passes(ev, new EventScope(world, Content, player, null, readOnly: true)))
                {
                    return false;
                }

                Character stranger = FamilyFactory.CreateStranger(world, Content, ofPartner ? partner! : player);
                if (ofPartner)
                {
                    // Tú también sabes quién es: queda en tu gente.
                    RelationshipRules.SetBond(world, player, stranger, RelationshipBond.None);
                }

                Occur(world, context, ev, player, null, stranger);
                return true;
            }

            List<Character> people = PeopleFor(world, player, ev.With)
                .Where(p => !ev.OnBirthday || world.Date.SameWeekOfYear(p.BirthDate))
                .Where(p => !(ev.PerPerson && ev.MaxTimes.HasValue && world.TimesHappened(ev.Id, player.Id, p.Id) >= ev.MaxTimes.Value))
                .ToList();
            while (people.Count > 0)
            {
                Character person = ev.With == "companero" || ev.With == "equipo" ? CloserClassmate(world, player, people, random) : people[random.NextInt(people.Count)];
                var scope = new EventScope(world, Content, player, null, readOnly: true, person);
                if (Passes(ev, scope))
                {
                    Occur(world, context, ev, player, null, person);
                    return true;
                }

                people.Remove(person);
            }

            return false;
        }

        /// <summary>
        /// En un curso no pasas el mismo tiempo con todos: un momento con un compañero cae
        /// más seguido con los que se quieren más (el peso crece con el cuadrado del cariño; cuenta
        /// el mayor de los dos, porque quien te quiere también te busca).
        /// Así se arma tu grupo y recuerdas sus nombres.
        /// </summary>
        private static Character CloserClassmate(World world, Character player, IReadOnlyList<Character> people, GameRandom random)
        {
            var weights = people.Select(p =>
            {
                int affection = Math.Max(RelationshipRules.Feelings(world, player, p).Affection, RelationshipRules.Feelings(world, p, player).Affection);
                return 1 + (affection * affection / 100);
            }).ToList();
            return people[random.PickWeightedIndex(weights)];
        }

        /// <summary>
        /// El jugador elige una opción de un evento pendiente: se aplican sus efectos,
        /// se anota en el historial y, si lo provocó una semilla, la semilla se cierra.
        /// </summary>
        public void Choose(World world, PendingEvent pending, int optionIndex) => Choose(world, pending, optionIndex, false);

        /// <summary>
        /// Como <see cref="Choose(World, PendingEvent, int)"/>; con <paramref name="byHabit"/> la eligió la
        /// costumbre (Desde los 18: el simulador vive la infancia).
        /// </summary>
        public void Choose(World world, PendingEvent pending, int optionIndex, bool byHabit)
        {
            if (!world.PendingEvents.Contains(pending))
            {
                throw new InvalidOperationException("Ese evento no está pendiente.");
            }

            if (!pending.AvailableOptions.Contains(optionIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(optionIndex), "Esa opción no está disponible.");
            }

            EventDefinition definition = Content.GetEvent(pending.EventId);
            Character subject = world.GetCharacter(pending.CharacterId);
            Seed? seed = pending.SeedId.HasValue ? world.Seeds.Get(pending.SeedId.Value) : null;
            world.RemovePendingEvent(pending);
            Character? person = PersonOf(world, pending);
            var condition = definition.Options[optionIndex].CompiledConditions;
            if (condition != null && !condition.IsTrue(new EventScope(world, Content, subject, seed, readOnly: true, person)))
            {
                // Entre que apareció el momento y se eligió, algo de la misma semana cambió (otro
                // sistema, otra decisión) y la opción ya no se puede: se anota sin sus efectos, en
                // vez de aplicar algo que ya no corresponde.
                Finish(world, definition, subject, seed, optionIndex, person?.Id, byHabit);
                return;
            }

            ApplyOption(world, definition, subject, seed, person, optionIndex, byHabit);
        }

        private void ApplyOption(World world, EventDefinition definition, Character subject, Seed? seed, Character? person, int optionIndex, bool byHabit = false)
        {
            var scope = new EventScope(world, Content, subject, seed, readOnly: false, person)
            {
                Origin = new SeedOrigin(definition.Id, definition.Options[optionIndex].TextKey, definition.Place, person?.Id),
            };
            using (world.Player.Because(StatCause.Moment, definition.Id, definition.Options[optionIndex].TextKey, person?.Id))
            {
                foreach (var effect in definition.Options[optionIndex].CompiledEffects)
                {
                    effect.Apply(scope);
                }
            }

            Finish(world, definition, subject, seed, optionIndex, person?.Id, byHabit);

            // La costumbre que vuelve (idea 42): lo que repites con alguien deja una semilla.
            HabitReturnDefinition? habit = definition.Options[optionIndex].HabitReturn;
            if (habit?.CompiledPlant != null && (definition.With == null || person != null)
                && HabitReturnRules.JustReached(world, definition.Id, subject.Id, optionIndex, person?.Id, habit.Times))
            {
                habit.CompiledPlant.Apply(scope);
            }
        }

        /// <summary>
        /// La regla propia que decide este evento, si hay una y su opción está disponible:
        /// devuelve la opción (índice en el evento) o null si hay que preguntar.
        /// </summary>
        public static int? RuleChoice(Character subject, EventDefinition definition, IReadOnlyList<int> available, out OwnRule? rule)
        {
            rule = null;
            if (!definition.AllowsOwnRule)
            {
                return null;
            }

            rule = subject.OwnRules.FirstOrDefault(r => r.Key == definition.RuleKey);
            if (rule == null)
            {
                return null;
            }

            foreach (int option in available)
            {
                if (definition.Options[option].RuleKey == rule.Choice)
                {
                    return option;
                }
            }

            rule = null;
            return null;
        }

        /// <summary>Con quién pasa el momento pendiente; null si es sin nadie o esa persona ya no está.</summary>
        public static Character? PersonOf(World world, PendingEvent pending) =>
            pending.PersonId.HasValue && world.TryGetCharacter(pending.PersonId.Value, out Character? person) ? person : null;

        private void Occur(World world, WeekContext? context, EventDefinition definition, Character subject, Seed? seed, Character? person)
        {
            var scope = new EventScope(world, Content, subject, seed, readOnly: false, person)
            {
                Origin = new SeedOrigin(definition.Id, null, definition.Place, person?.Id),
            };
            using (world.Player.Because(StatCause.Moment, definition.Id, string.Empty, person?.Id))
            {
                foreach (var effect in definition.CompiledEffects)
                {
                    effect.Apply(scope);
                }
            }

            var readScope = new EventScope(world, Content, subject, seed, readOnly: true, person);
            var options = new List<int>();
            for (int i = 0; i < definition.Options.Count; i++)
            {
                var condition = definition.Options[i].CompiledConditions;
                if (condition == null || condition.IsTrue(readScope))
                {
                    options.Add(i);
                }
            }

            if (definition.KeyDay)
            {
                context?.RequestStop(definition.Id);
            }

            if (options.Count == 0)
            {
                Finish(world, definition, subject, seed, null, person?.Id);
                return;
            }

            // Lo ya decidido no se vuelve a preguntar: si el jugador tiene una regla, se elige sola.
            int? ruled = RuleChoice(subject, definition, options, out OwnRule? rule);
            if (ruled.HasValue && rule != null)
            {
                rule.TimesUsed++;
                rule.LastUsed = world.Date;
                ApplyOption(world, definition, subject, seed, person, ruled.Value);
                return;
            }

            var pending = new PendingEvent(definition.Id, subject.Id, world.Date, seed?.Id, options, person?.Id);

            // Vida ágil (P4a): la rutina que llega sola la decide la costumbre, sin detener el tiempo.
            if (context != null && HabitRules.DecidedByHabit(world, definition, subject, seed, person?.Id))
            {
                ApplyOption(world, definition, subject, seed, person, HabitRules.Choose(world, Content, pending), byHabit: true);
                return;
            }

            // Una decisión chica que llega sola en la semana (no la que el jugador pide) es una carta:
            // no detiene el tiempo y espera al cierre del mes, como mucho MaxCardsPerMonth.
            // Al juntar los momentos del período, lo que prepara algo que viene pronto (estudiar para la
            // prueba anunciada) no puede esperar al cierre: la prueba se da antes. Lo decide la costumbre
            // en su semana (tu última elección o tus rasgos, como en Vida ágil), nunca al azar puro.
            if (context != null && context.HoldsMoments && definition.DecidedOnTime && subject.Id == world.PlayerId)
            {
                ApplyOption(world, definition, subject, seed, person, HabitRules.Choose(world, Content, pending), byHabit: true);
                return;
            }

            if (context != null && definition.Card && seed == null && subject.Id == world.PlayerId && options.Count == 2
                && world.Cards.Count(c => c.CharacterId == subject.Id) < MaxCardsPerMonth)
            {
                world.AddCard(pending);
                return;
            }

            // Lo que el jugador agendó (la hora médica, la visita a la casa, la entrevista en la oficina)
            // se vive en su fecha: aun juntando momentos, el período termina esa semana.
            if (context != null && context.HoldsMoments && definition.OnPlayerDate && subject.Id == world.PlayerId)
            {
                context.EndPeriod();
            }

            world.AddPendingEvent(pending);
        }

        /// <summary>
        /// Una carta que ya no corresponde se cae sin pasar nada: su persona murió o lo que la hizo
        /// posible ya no es así (perdiste la pega antes de responder lo de la pega).
        /// </summary>
        private void DropStaleCards(World world)
        {
            foreach (PendingEvent card in world.Cards.ToList())
            {
                if (!StillFits(world, card))
                {
                    world.RemoveCard(card);
                }
            }
        }

        /// <summary>Si la carta todavía calza: su persona sigue viva y las condiciones del evento se cumplen.</summary>
        private bool StillFits(World world, PendingEvent card)
        {
            if (!world.TryGetCharacter(card.CharacterId, out Character? subject) || subject == null || !subject.IsAlive
                || !Content.TryGetEvent(card.EventId, out EventDefinition? definition) || definition == null)
            {
                return false;
            }

            Character? person = PersonOf(world, card);
            if (card.PersonId.HasValue && (person == null || !person.IsAlive))
            {
                return false;
            }

            var condition = definition.CompiledConditions;
            return condition == null || condition.IsTrue(new EventScope(world, Content, subject, null, readOnly: true, person));
        }

        /// <summary>
        /// Si un momento juntado para el cierre del período todavía puede vivirse: su persona sigue viva,
        /// su semilla sigue abierta y, si sus opciones necesitan que algo siga igual, sigue igual.
        /// </summary>
        public bool StillFitsMoment(World world, PendingEvent pending)
        {
            if (!world.TryGetCharacter(pending.CharacterId, out Character? subject) || subject == null || !subject.IsAlive
                || !Content.TryGetEvent(pending.EventId, out EventDefinition? definition) || definition == null)
            {
                return false;
            }

            Character? person = PersonOf(world, pending);
            if (pending.PersonId.HasValue && person == null)
            {
                return false;
            }

            Seed? seed = pending.SeedId.HasValue ? world.Seeds.Get(pending.SeedId.Value) : null;
            if (pending.SeedId.HasValue && (seed == null || !seed.IsOpen))
            {
                return false;
            }

            // Lo que ya no calza pero no necesita que siga igual (las Fiestas Patrias, un cumpleaños en el
            // colegio) igual se vive al cierre: pasó. Se cae lo que ya no se puede aplicar (la pega que
            // perdiste, la pareja con que terminaste) y lo que era con alguien que murió después (el
            // momento con quien ya había muerto es por esa persona: el velorio, el duelo).
            bool personDied = person != null && !person.IsAlive && !(person.DeathDate.HasValue && person.DeathDate.Value <= pending.Date);
            var condition = definition.CompiledConditions;
            if (!personDied && !definition.NeedsStateToApply)
            {
                return true;
            }

            if (personDied)
            {
                return false;
            }

            return condition == null || condition.IsTrue(new EventScope(world, Content, subject, seed, readOnly: true, person));
        }

        /// <summary>
        /// Vuelve a mirar qué opciones de un momento juntado se pueden elegir hoy: deja solo las que
        /// siguen calzando (nunca agrega). Devuelve false si no queda ninguna: el momento se cae.
        /// </summary>
        public bool NarrowHeldOptions(World world, PendingEvent pending)
        {
            if (!world.TryGetCharacter(pending.CharacterId, out Character? subject) || subject == null
                || !Content.TryGetEvent(pending.EventId, out EventDefinition? definition) || definition == null)
            {
                return false;
            }

            Seed? seed = pending.SeedId.HasValue ? world.Seeds.Get(pending.SeedId.Value) : null;
            var scope = new EventScope(world, Content, subject, seed, readOnly: true, PersonOf(world, pending));
            var options = new List<int>();
            foreach (int index in pending.AvailableOptions)
            {
                var condition = definition.Options[index].CompiledConditions;
                if (condition == null || condition.IsTrue(scope))
                {
                    options.Add(index);
                }
            }

            if (options.Count != pending.AvailableOptions.Count)
            {
                pending.NarrowOptions(options);
            }

            return options.Count > 0;
        }

        /// <summary>
        /// Un momento juntado que venció antes del cierre (ya no calza) sale de la espera sin efectos:
        /// queda anotado que pasó, sin elección, como la carta que ya no corresponde.
        /// </summary>
        public void Expire(World world, PendingEvent pending)
        {
            if (!world.PendingEvents.Contains(pending))
            {
                throw new InvalidOperationException("Ese momento no está esperando.");
            }

            world.RemovePendingEvent(pending);
            if (Content.TryGetEvent(pending.EventId, out EventDefinition? definition) && definition != null
                && world.TryGetCharacter(pending.CharacterId, out Character? subject) && subject != null)
            {
                Finish(world, definition, subject, null, null, pending.PersonId);
            }
        }

        /// <summary>Cuántas cartas pueden esperar a la vez (las del mes): el boceto muestra "2 de 4".</summary>
        public const int MaxCardsPerMonth = 4;

        /// <summary>
        /// Cuántos momentos se juntan como mucho para el cierre de un período (pedido de Isaias del
        /// 10-12-2026: "pueden ser 3, 4, 5, 6 en conjunto, como lo hace With Life"). Con esa cantidad
        /// esperando no llegan más, como cuando un momento detenía el tiempo.
        /// </summary>
        public const int MaxHeldMoments = 6;

        /// <summary>
        /// El jugador responde una carta (D15-7): como <see cref="Choose"/>, pero la carta sale de la mano
        /// del mes. Lo que pasa se aplica ahora, al responderla.
        /// </summary>
        public void ChooseCard(World world, PendingEvent card, int optionIndex) => ChooseCard(world, card, optionIndex, false);

        /// <summary>
        /// Como <see cref="ChooseCard(World, PendingEvent, int)"/>; con <paramref name="byHabit"/> la eligió
        /// la costumbre (quedó sin responder) y el capítulo lo cuenta así.
        /// </summary>
        public void ChooseCard(World world, PendingEvent card, int optionIndex, bool byHabit)
        {
            if (!world.Cards.Contains(card))
            {
                throw new InvalidOperationException("Esa carta no está esperando.");
            }

            if (!card.AvailableOptions.Contains(optionIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(optionIndex), "Esa opción no está disponible.");
            }

            EventDefinition definition = Content.GetEvent(card.EventId);
            Character subject = world.GetCharacter(card.CharacterId);
            bool fits = StillFits(world, card);
            world.RemoveCard(card);
            if (!fits)
            {
                // La carta ya no corresponde (su persona no está, o perdiste lo que la hacía posible): se cae.
                return;
            }

            Character? person = PersonOf(world, card);

            var condition = definition.Options[optionIndex].CompiledConditions;
            if (condition != null && !condition.IsTrue(new EventScope(world, Content, subject, null, readOnly: true, person)))
            {
                // Desde que llegó la carta algo cambió y esa opción ya no se puede: se anota sin efectos.
                Finish(world, definition, subject, null, optionIndex, person?.Id, byHabit);
                return;
            }

            ApplyOption(world, definition, subject, null, person, optionIndex, byHabit);
        }

        private static void Finish(World world, EventDefinition definition, Character subject, Seed? seed, int? option, int? personId = null, bool byHabit = false)
        {
            world.RecordEvent(new EventRecord(world.Date, definition.Id, subject.Id, option, personId, byHabit));
            if (seed != null && seed.IsOpen)
            {
                world.Seeds.Resolve(seed, world.Date);
            }
        }

        /// <summary>
        /// Quiénes calzan con el "con" de un momento: como en Mensajito, o los conocidos y cualquiera
        /// con quien tenga relación (como en las acciones, ver Life.ActionRules.People).
        /// Alguien nuevo todavía no existe: nadie.
        /// </summary>
        private IReadOnlyList<Character> PeopleFor(World world, Character player, string role)
        {
            if (EventDefinition.IsNewPersonRole(role))
            {
                return Array.Empty<Character>();
            }

            if (role == EventDefinition.DeceasedRole)
            {
                return GriefRules.Departed(world, player);
            }

            return Array.IndexOf(ActionDefinition.ExtraRoles, role) >= 0
                ? ActionRules.People(world, Content, player, role)
                : ChatSystem.PeopleAs(world, player, role, minAge: 0);
        }

        private static bool CanHappen(World world, EventDefinition definition, Character player, EventScope scope) =>
            CanRepeat(world, definition, player) && Passes(definition, scope);

        /// <summary>Si el evento todavía puede pasar: no es único ya vivido, no llegó a su tope ni está en espera.</summary>
        private static bool CanRepeat(World world, EventDefinition definition, Character player) =>
            !(definition.Unique && HasHappened(world, definition.Id, player.Id))
            && !(definition.MaxTimes.HasValue && !definition.PerPerson && world.TimesHappened(definition.Id, player.Id) >= definition.MaxTimes.Value)
            && !InCooldown(world, definition, player.Id)
            // Una carta que todavía espera respuesta no vuelve a llegar el mismo mes.
            && !(definition.Card && world.Cards.Any(c => c.EventId == definition.Id && c.CharacterId == player.Id))
            // Un momento juntado para el cierre del período no vuelve a llegar antes de vivirlo.
            && !world.PendingEvents.Any(p => p.EventId == definition.Id && p.CharacterId == player.Id)
            // "viene_de" (tanda 3): solo si el jugador hizo antes eso en un módulo, una vez por cada cosa.
            && (definition.ComesFrom == null || ComesFromRules.Source(world, definition, player) != null);

        /// <summary>Si el momento es de todos los países o del país donde vive esa persona.</summary>
        private static bool InCountry(EventDefinition definition, Character subject) =>
            definition.CountryId == null || subject.Residence?.CountryId == definition.CountryId;

        private static bool Passes(EventDefinition definition, EventScope scope) =>
            InCountry(definition, scope.Subject)
            && !(Health.SickLeaveRules.OnLeave(scope.Subject, scope.World.Date) && Health.SickLeaveRules.Holds(definition))
            && !Health.DisabilityAidRules.Holds(scope.Content, scope.Subject, definition)
            && (definition.CompiledConditions == null || definition.CompiledConditions.IsTrue(scope));

        private static bool HasHappened(World world, string eventId, int characterId) =>
            world.EventHistory.Any(r => r.EventId == eventId && r.CharacterId == characterId);

        /// <summary>Si pasó hace poco y todavía no puede volver a pasar.</summary>
        internal static bool InCooldown(World world, EventDefinition definition, int characterId)
        {
            if (definition.CooldownWeeks <= 0)
            {
                return false;
            }

            for (int i = world.EventHistory.Count - 1; i >= 0; i--)
            {
                EventRecord record = world.EventHistory[i];
                if (record.EventId == definition.Id && record.CharacterId == characterId)
                {
                    return world.Date.WeeksSince(record.Date) < definition.CooldownWeeks;
                }
            }

            return false;
        }

        private static EventDefinition PickWeighted(List<EventDefinition> candidates, GameRandom random)
        {
            int total = candidates.Sum(c => c.Weight);
            int roll = random.NextInt(total);
            foreach (EventDefinition candidate in candidates)
            {
                roll -= candidate.Weight;
                if (roll < 0)
                {
                    return candidate;
                }
            }

            return candidates[candidates.Count - 1];
        }
    }
}
