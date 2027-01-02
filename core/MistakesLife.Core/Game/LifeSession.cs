using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Education;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Saving;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Game
{
    /// <summary>
    /// Una partida lista para jugar: arma el mundo y el ciclo semanal con todos
    /// los sistemas, en el orden correcto. La usan la consola, el simulador de
    /// vidas y, más adelante, Unity. Ninguno de ellos debe armar el ciclo a mano.
    /// </summary>
    public sealed class LifeSession
    {
        private readonly WeekCycle _cycle;

        private readonly RoutineSystem _routine;
        private int _journalRead;

        public LifeSession(ContentDatabase content, ulong seed)
            : this(content, seed, new SeedRules(), new EventRules())
        {
        }

        public LifeSession(ContentDatabase content, ulong seed, SeedRules seedRules, EventRules eventRules)
            : this(content, seed, null, seedRules, eventRules)
        {
        }

        /// <summary>
        /// Partida nueva que nace en un país elegido (por ejemplo "pais.argentina").
        /// Con null, el país sale al azar según los paquetes.
        /// </summary>
        public LifeSession(ContentDatabase content, ulong seed, string? countryId)
            : this(content, seed, countryId, new SeedRules(), new EventRules())
        {
        }

        public LifeSession(ContentDatabase content, ulong seed, string? countryId, SeedRules seedRules, EventRules eventRules)
            : this(content ?? throw new ArgumentNullException(nameof(content)), NewWorld(content, seed, countryId), seedRules, eventRules, 0)
        {
            TimeMachine.SetCharges(TimeMachine.StartingCharges);
        }

        /// <summary>Partida nueva con lo que el jugador fijó en "Crear tu vida" (P4c).</summary>
        public LifeSession(ContentDatabase content, ulong seed, BirthChoice choice)
            : this(content ?? throw new ArgumentNullException(nameof(content)), NewWorld(content, seed, choice), new SeedRules(), new EventRules(), 0)
        {
            TimeMachine.SetCharges(TimeMachine.StartingCharges);
        }

        /// <summary>
        /// Arma la partida sobre un mundo que ya existe (por ejemplo, uno cargado
        /// desde un guardado). El ciclo semanal se arma igual que en una partida nueva.
        /// </summary>
        internal LifeSession(ContentDatabase content, World world, SeedRules seedRules, EventRules eventRules, int journalRead)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            World = world ?? throw new ArgumentNullException(nameof(world));
            _journalRead = journalRead;
            TimeMachine = new TimeMachine(0);
            Events = new EventSystem(content, eventRules);
            _routine = new RoutineSystem(content);
            _cycle = new WeekCycle()
                .Register(new YearBookSystem())
                .Register(new PaceSystem())
                .Register(new StatusSystem(content))
                .Register(new Education.SchoolSystem(content))
                .Register(_routine)
                .Register(new EconomySystem(content))
                .Register(new NewsSystem(content))
                .Register(new Courts.CourtSystem(content))
                .Register(new Work.OccupationSystem(content))
                .Register(new PayrollSystem(content))
                .Register(new Work.VacationSystem(content))
                .Register(new Work.VentureSystem(content))
                .Register(new PensionSystem(content))
                .Register(new UnemploymentInsuranceSystem(content))
                .Register(new TaxSystem(content))
                .Register(new SavingsSystem(content))
                .Register(new StockMarketSystem(content))
                .Register(new CreditCardSystem(content))
                .Register(new ExpenseSystem(content))
                .Register(new DebtSystem(content))
                .Register(new CreditScoreSystem(content))
                .Register(new EducationSystem(content))
                .Register(new Education.StudySystem(content))
                .Register(new Education.GradeSystem(content))
                .Register(new Education.StudentCouncilSystem(content))
                .Register(new CareerSystem(content))
                .Register(new Education.UniversitySystem(content))
                .Register(new CompanySystem(content))
                .Register(new JobSearchSystem(content))
                .Register(new Work.WorkSystem(content))
                .Register(new Work.ContractSystem(content))
                .Register(new Work.WorkTaskSystem(content))
                .Register(new AgingSystem())
                .Register(new EnergySystem(content))
                .Register(new LooksSystem(content))
                .Register(new FaceSystem(content))
                .Register(new MortalitySystem(content))
                .Register(new HeldInheritanceSystem())
                .Register(new FamilyPhotoSystem())
                .Register(new GriefSystem())
                .Register(new Health.AppointmentSystem())
                .Register(new HomePurchaseSystem(content))
                .Register(new HomeRentalSystem(content))
                .Register(new HomeSaleSystem(content))
                .Register(new HomeForeclosureSystem(content))
                .Register(new Health.SickLeaveSystem(content))
                .Register(new Health.TherapySystem(content))
                .Register(new Health.FertilitySystem(content))
                .Register(new Health.UntreatedSystem(content))
                .Register(new Health.DisabilitySystem(content))
                .Register(new Night.NightSystem(content))
                .Register(new RelativesFamilySystem(content))
                .Register(new PeopleWorkSystem(content))
                .Register(new InterestingPeopleSystem(content))
                .Register(new RelationshipSystem())
                .Register(new RoommateAdSystem(content))
                .Register(new SeedSystem(seedRules))
                .Register(Events)
                .Register(new BirthdaySystem())
                .Register(new MailSystem(content))
                .Register(new ChatSystem(content))
                .Register(new FamilyGroupSystem(content))
                .Register(new InstanteSystem(content))
                .Register(new MiTuboSystem(content))
                .Register(new FlechazoSystem(content))
                .Register(new WishSystem(content))
                .Register(new PaperSystem(content));
        }

        private static World NewWorld(ContentDatabase content, ulong seed, string? countryId) =>
            NewWorld(content, seed, new BirthChoice { CountryId = countryId });

        private static World NewWorld(ContentDatabase content, ulong seed, BirthChoice choice)
        {
            World world = WorldFactory.CreateNewLife(seed, content, choice);
            EconomySystem.Initialize(world, content);
            return world;
        }

        /// <summary>
        /// Carga una partida guardada con <see cref="SaveToText"/>. El contenido
        /// (paquetes) debe ser el mismo con que se jugó, o una versión más nueva.
        /// </summary>
        /// <exception cref="SaveFormatException">Si el texto no es un guardado válido.</exception>
        public static LifeSession Load(ContentDatabase content, string text) =>
            SaveGame.FromText(content, text, new SeedRules(), new EventRules());

        /// <summary>Igual que <see cref="Load(ContentDatabase, string)"/>, con reglas de semillas y eventos propias.</summary>
        public static LifeSession Load(ContentDatabase content, string text, SeedRules seedRules, EventRules eventRules) =>
            SaveGame.FromText(content, text, seedRules, eventRules);

        /// <summary>Carga una partida guardada con <see cref="SaveToBytes"/>.</summary>
        /// <exception cref="SaveFormatException">Si los bytes no son un guardado válido.</exception>
        public static LifeSession LoadFromBytes(ContentDatabase content, byte[] data) =>
            SaveGame.FromBytes(content, data, new SeedRules(), new EventRules());

        /// <summary>
        /// Guarda la partida completa como texto (JSON). No escribe archivos: quien
        /// la usa (Unity, la consola) decide dónde dejarla.
        /// </summary>
        public string SaveToText() => SaveGame.ToText(this);

        /// <summary>Guarda la partida completa comprimida, más liviana para el celular.</summary>
        public byte[] SaveToBytes() => SaveGame.ToBytes(this);

        /// <summary>Cuántas líneas del diario ya se entregaron con <see cref="TakeNewJournalEntries"/>.</summary>
        internal int JournalRead => _journalRead;

        public ContentDatabase Content { get; }

        /// <summary>
        /// El mundo de la partida. Cambia por otro al volver al pasado
        /// (<see cref="GoBack(int)"/>): no conviene guardarlo aparte, siempre
        /// pedirlo aquí.
        /// </summary>
        public World World { get; private set; }

        /// <summary>Volver al pasado: fotos del mundo, cargas y etapas ya vividas de nuevo.</summary>
        public TimeMachine TimeMachine { get; }

        public EventSystem Events { get; }

        /// <summary>El evento que espera la decisión del jugador, si lo hay.</summary>
        public PendingEvent? Pending => World.PendingEvents.FirstOrDefault(p => p.CharacterId == World.PlayerId);

        /// <summary>
        /// Las decisiones chicas del mes que esperan como cartas (D15-7, idea 17), en el orden en
        /// que llegaron. No detienen el tiempo: se juntan y se responden al cerrar el mes.
        /// </summary>
        public IReadOnlyList<PendingEvent> Cards => World.Cards.Where(c => c.CharacterId == World.PlayerId).ToList();

        /// <summary>Responde una carta del mes (su posición en <see cref="Cards"/>) con una de sus dos opciones.</summary>
        public void ChooseCard(int cardIndex, int optionIndex)
        {
            IReadOnlyList<PendingEvent> cards = Cards;
            if (cardIndex < 0 || cardIndex >= cards.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(cardIndex), "No hay una carta en esa posición.");
            }

            Events.ChooseCard(World, cards[cardIndex], optionIndex);
        }

        /// <summary>
        /// Las cartas que quedaron sin responder al seguir avanzando se deciden por costumbre: según
        /// los rasgos del personaje (la tendencia de cada opción), nunca al azar puro. La pantalla
        /// siempre pide responderlas; esto es para el simulador y para quien sigue sin mirar.
        /// </summary>
        private void DecideCardsByHabit()
        {
            var decider = new Decisions.AutoDecider(Content);
            foreach (PendingEvent card in Cards)
            {
                GameRandom random = World.Random.Fork($"cartas.{card.EventId}.{World.Date.TotalWeeks}");
                Events.ChooseCard(World, card, decider.Choose(World, card, random), byHabit: true);
            }
        }

        public int PlayerAgeInYears => World.Player.AgeInYears(World.Date);

        /// <summary>La forma de vivir de la partida (P4a): Vida intensa o Vida ágil.</summary>
        public LifePace Pace => World.Pace;

        /// <summary>La forma de vivir que rige al cerrar el año, si el jugador la cambió; null si no.</summary>
        public LifePace? NextPace => World.NextPace;

        /// <summary>
        /// Fija la forma de vivir con que empieza la vida (paso "¿Cómo la vives?" de Nueva vida). Rige
        /// desde ya: todavía no se ha vivido nada.
        /// </summary>
        public void StartWithPace(LifePace pace)
        {
            World.Pace = pace;
            World.NextPace = null;
        }

        /// <summary>
        /// Desde los 18 (P4d, paso "¿Desde cuándo la vives?" de Nueva vida): el simulador vive la infancia con
        /// las mismas reglas reales y todo lo del jugador lo decide su costumbre (sus rasgos, nunca al azar
        /// puro). Se detiene al empezar el último año del colegio de su país (en Chile 4° medio, con la PAES
        /// en noviembre; en Argentina el último año del secundario) o a los 18 si ya no va al colegio. Solo
        /// se puede al empezar la vida. Devuelve las semanas vividas.
        /// </summary>
        public int LiveChildhood()
        {
            if (World.TookOverDate.HasValue || World.EventHistory.Any(r => r.CharacterId == World.PlayerId))
            {
                throw new InvalidOperationException("La infancia se vive sola solo al empezar la vida.");
            }

            // Sin fotos de Volver al pasado durante la infancia que no viviste: la primera es la de cuando la tomas.
            bool photos = TimeMachine.Enabled;
            TimeMachine.Enabled = false;
            World.LivingChildhood = true;
            int total = 0;
            try
            {
                while (World.Player.IsAlive && !ReadyToTakeOver())
                {
                    PendingEvent? pending = Pending;
                    if (pending != null)
                    {
                        // Lo que llega por otro camino (una llamada, algo agendado) también lo decide la costumbre.
                        Events.Choose(World, pending, MistakesLife.Core.Events.HabitRules.Choose(World, Content, pending), byHabit: true);
                        continue;
                    }

                    total += Advance(1);
                }
            }
            finally
            {
                World.LivingChildhood = false;
                TimeMachine.Enabled = photos;
            }

            World.TookOverDate = World.Date;
            TakeSnapshots();
            return total;
        }

        /// <summary>
        /// Si el jugador ya está en el último año del colegio de su país (el último curso de la última etapa
        /// con curso) o cumplió 18.
        /// </summary>
        private bool ReadyToTakeOver() => World.Player.AgeInYears(World.Date) >= 18 || InLastSchoolYear;

        /// <summary>Si el jugador está en el último año del colegio de su país (4° medio en Chile).</summary>
        public bool InLastSchoolYear
        {
            get
            {
                Character player = World.Player;
                if (player.SchoolClass == null || player.Residence == null)
                {
                    return false;
                }

                EducationStageDefinition? last = Content.GetCountry(player.Residence.CountryId).EducationStages.LastOrDefault(s => s.HasClass);
                return last != null && player.SchoolClass.StageId == last.Id && player.SchoolClass.Level >= last.ToAge - last.FromAge;
            }
        }

        /// <summary>
        /// Cambia la forma de vivir desde Configuración: rige al cerrar el año (la primera semana del año
        /// que viene). Volver a elegir la que ya rige anula el cambio que esperaba.
        /// </summary>
        public void ChangePace(LifePace pace) => World.NextPace = pace == World.Pace ? (LifePace?)null : pace;

        /// <summary>
        /// "Decido yo desde ahora" (idea 39): ese momento de rutina deja de decidirlo la costumbre y detiene
        /// el tiempo; con false vuelve a decidirlo la costumbre. Rige desde ya.
        /// </summary>
        public void SetDecideYourself(string eventId, bool yourself) => World.SetDecideYourself(eventId, yourself);

        /// <summary>
        /// La estrella de una persona (pausa por persona, idea 45): todo lo que pase con ella detiene el
        /// tiempo, aunque sea rutina. Con false se quita.
        /// </summary>
        public void SetPausePerson(int personId, bool pause) => World.SetPausePerson(personId, pause);

        /// <summary>
        /// Le pone nombre a tu guagua recién nacida (D8-5a, idea K): lo escribes o lo eliges con el dado.
        /// Solo en sus primeras semanas.
        /// </summary>
        public void NameChild(int childId, string firstName)
        {
            if (!World.TryGetCharacter(childId, out Character? child))
            {
                throw new System.ArgumentException($"No existe la persona {childId}.", nameof(childId));
            }

            MistakesLife.Core.Health.FertilityRules.NameChild(World, World.Player, child, firstName);
        }

        /// <summary>Inscriben a la guagua recién nacida (D8-5c-2): queda el nombre y cómo lo eligieron con su pareja.</summary>
        public string RegisterChildName(int childId, string firstName)
        {
            RequireNoPending();
            if (!World.TryGetCharacter(childId, out Character? child))
            {
                throw new System.ArgumentException($"No existe la persona {childId}.", nameof(childId));
            }

            return Health.ChildNameRules.Register(World, Content, World.Player, child, firstName);
        }

        /// <summary>Apaga (o vuelve a encender) una parte de la vida en "Qué te detiene el tiempo" ("trabajo", "estudios"…).</summary>
        public void SetQuietTopic(string topic, bool quiet)
        {
            if (System.Array.IndexOf(MistakesLife.Core.Events.MomentTopics.All, topic) < 0)
            {
                throw new System.ArgumentException($"No existe el tema '{topic}'.", nameof(topic));
            }

            World.SetQuietTopic(topic, quiet);
        }

        /// <summary>
        /// Avanza hasta <paramref name="maxWeeks"/> semanas; se detiene antes si
        /// llega un evento o un día clave. Devuelve las semanas que pasaron.
        /// </summary>
        public int Advance(int maxWeeks) => Advance(maxWeeks, false);

        /// <summary>
        /// Vive el período completo que pidió el jugador (una semana, un mes o un año): el tiempo no se
        /// detiene a mitad. Los momentos que llegan se juntan y, al cerrar el período, salen todos
        /// seguidos, el momento clave primero (pedido de Isaias del 10-12-2026, como With Life y
        /// BitLife). Solo la muerte del jugador corta el período antes. Devuelve las semanas que pasaron.
        /// </summary>
        /// <remarks>Una semana sola se vive como siempre: el momento sale al terminarla, en su semana.</remarks>
        public int AdvancePeriod(int weeks) => Advance(weeks, weeks > 1);

        /// <summary>
        /// Cuántos momentos salieron juntos al cerrar el último período (los que se juntaron más una
        /// llamada que siguió en el mismo minuto). 0 si no salió ninguno.
        /// </summary>
        public int MomentsInBatch { get; private set; }

        /// <summary>
        /// Los momentos (sus ids) que vencieron antes del cierre del último período: ya no calzaban
        /// (su persona murió, lo que los hizo posibles cambió) y salieron sin efectos.
        /// </summary>
        public IReadOnlyList<string> ExpiredInBatch { get; private set; } = Array.Empty<string>();

        /// <summary>
        /// Los momentos de la tanda que vencieron antes de vivirse (al cierre o por lo que elegiste en
        /// otro de la tanda), con su fecha y su persona: la cartola del cierre dice "ya no corría".
        /// </summary>
        public IReadOnlyList<PendingEvent> ExpiredMoments => _expiredMoments;

        private readonly List<PendingEvent> _expiredMoments = new List<PendingEvent>();

        /// <summary>Lo que el jugador eligió en los momentos de la tanda del último período, en orden.</summary>
        public IReadOnlyList<BatchChoice> ChosenInBatch => _chosenInBatch;

        private readonly List<BatchChoice> _chosenInBatch = new List<BatchChoice>();

        /// <summary>Cuántas semanas pasaron en el último período con momentos juntos (0 si no se juntaron).</summary>
        public int PeriodWeeks { get; private set; }

        /// <summary>
        /// Si la tanda del último período ya se vivió entera (salieron 2 o más juntos y no queda
        /// ninguno): toca la cartola del cierre (P4g-2, idea 8).
        /// </summary>
        public bool BatchOver => MomentsInBatch >= 2 && MomentsWaiting == 0 && World.Player.IsAlive;

        /// <summary>Cuántos momentos del jugador esperan respuesta ahora, contando el que se vive.</summary>
        public int MomentsWaiting => World.PendingEvents.Count(p => p.CharacterId == World.PlayerId);

        /// <summary>
        /// Si el último período se cerró recién (sin avanzar después): las cartas del mes que quedaron
        /// esperando se responden ahora, aunque el período no termine justo al empezar un mes.
        /// </summary>
        public bool PeriodJustClosed { get; private set; }

        private int Advance(int maxWeeks, bool holdMoments)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Primero hay que responder el evento pendiente.");
            }

            // Una tarde de estudio a medias termina con lo que alcanzó a responder.
            if (Study != null && !Study.Finished)
            {
                FinishStudy();
            }

            // Desde aquí se cuenta qué movió tus números (lo que la costumbre responda ya es parte de este período).
            World.Player.StartLedger(World.Date);
            DecideCardsByHabit();
            Study = null;
            CallInterview = null;
            MeetingInterview = null;

            // Con la máquina del tiempo encendida, el tiempo se para un momento
            // al empezar cada etapa de la vida, para sacar su foto, y sigue.
            // La primera foto (la del nacimiento, o la de una partida vieja) se saca
            // al empezar a avanzar.
            TakeSnapshots();
            MomentsInBatch = 0;
            ExpiredInBatch = Array.Empty<string>();
            _expiredMoments.Clear();
            _chosenInBatch.Clear();
            PeriodWeeks = 0;
            PeriodJustClosed = false;
            int total = 0;
            while (total < maxWeeks && World.Player.IsAlive)
            {
                int step = maxWeeks - total;
                int? toNextStage = TimeMachine.Enabled ? LifeStages.WeeksToNextStage(World.Player.AgeInWeeks(World.Date)) : null;
                if (toNextStage.HasValue && toNextStage.Value < step)
                {
                    step = toNextStage.Value;
                }

                total += _cycle.AdvanceWeeks(World, step, holdMoments, out bool stopped);
                if (holdMoments)
                {
                    // Con momentos juntados no se saca la foto "antes de decidir" a mitad del período:
                    // se saca al cerrarlo, antes del primero.
                    TakeSnapshots(stageOnly: Pending != null);
                }
                else
                {
                    TakeSnapshots();
                }

                if (stopped)
                {
                    break;
                }
            }

            if (holdMoments)
            {
                PeriodWeeks = total;
                CloseBatch();
                TakeSnapshots();
                PeriodJustClosed = World.Player.IsAlive;
            }

            StartWorkMonth();
            return total;
        }

        /// <summary>
        /// Al parar en la primera semana del mes, la tarea nueva de la pega ya está puesta: así se ve en Trabajo y se
        /// puede hacer con el tiempo parado. Espera a que se respondan los momentos (puede haber uno de la tarea anterior).
        /// </summary>
        private void StartWorkMonth()
        {
            if (Pending == null && World.Player.IsAlive && World.Date.IsFirstWeekOfMonth)
            {
                Work.WorkTaskRules.StartMonth(World, Content, World.Player, World.Date);
            }
        }

        /// <summary>
        /// Al cerrar el período: se caen los momentos que ya no pueden pasar (su persona murió) y los
        /// demás quedan en orden: los momentos clave primero, luego los "importante" y después por fecha.
        /// </summary>
        private void CloseBatch()
        {
            ExpireWhatNoLongerFits();

            List<PendingEvent> ordered = World.PendingEvents
                .OrderBy(MomentRank)
                .ThenBy(p => p.Date.TotalWeeks)
                .ToList();
            World.OrderPendingEvents(ordered);
            MomentsInBatch = MomentsWaiting;
        }

        /// <summary>
        /// Saca de la espera los momentos que ya no se pueden vivir: al cerrar el período, o porque lo que
        /// elegiste en uno de la tanda cambió las cosas (renunciaste, y la tarea de la pega ya no va).
        /// </summary>
        private void ExpireWhatNoLongerFits()
        {
            var expired = new List<string>(ExpiredInBatch);
            foreach (PendingEvent pending in World.PendingEvents.ToList())
            {
                if (!Events.StillFitsMoment(World, pending) || !Events.NarrowHeldOptions(World, pending))
                {
                    expired.Add(pending.EventId);
                    _expiredMoments.Add(pending);
                    Events.Expire(World, pending);
                }
            }

            ExpiredInBatch = expired;
        }

        /// <summary>
        /// En qué lugar sale el momento en la tanda: 0 el momento clave ("dia_clave"), 1 lo que el paquete
        /// marca "importante" (lo que detiene el tiempo también en Vida ágil), 2 el resto.
        /// </summary>
        public int MomentRank(PendingEvent pending)
        {
            if (!Content.TryGetEvent(pending.EventId, out EventDefinition? definition) || definition == null)
            {
                return 2;
            }

            return definition.KeyDay ? 0 : definition.Important ? 1 : 2;
        }

        /// <summary>Si el momento es clave (un "dia_clave"): sale primero en la tanda del período.</summary>
        public bool IsKeyMoment(PendingEvent pending) =>
            Content.TryGetEvent(pending.EventId, out EventDefinition? definition) && definition != null && definition.KeyDay;

        /// <summary>
        /// Vuelve al pasado: la partida sigue desde esa foto del mundo, como si lo
        /// que vino después no hubiera pasado. Gasta una carga y la etapa de la
        /// foto ya no se puede volver a vivir. El jugador conserva una intuición
        /// en su diario y, si la foto es de antes de una decisión, la opción que
        /// eligió la otra vez queda en <see cref="TimeMachine.PreviousChoice"/>.
        /// </summary>
        /// <remarks>
        /// Con una decisión por delante no se vuelve al pasado: se decide (Isaias, 06-12-2026).
        /// Volver al pasado es para deshacer una decisión ya tomada, desde la pantalla principal.
        /// </remarks>
        /// <exception cref="InvalidOperationException">Si hay una decisión pendiente, no quedan cargas, la etapa ya se volvió a vivir o la foto no existe.</exception>
        public void GoBack(int snapshotId)
        {
            if (!CanGoBackNow)
            {
                throw new InvalidOperationException("Hay una decisión pendiente: primero se decide, después se puede volver al pasado.");
            }

            WorldSnapshot snapshot = TimeMachine.Snapshots.FirstOrDefault(s => s.Id == snapshotId)
                ?? throw new InvalidOperationException($"No hay una foto del mundo número {snapshotId}.");

            // Lo que eligió esa vez, antes de que ese futuro se borre.
            int? previous = null;
            if (snapshot.Kind == SnapshotKind.BeforeDecision)
            {
                previous = World.EventHistory
                    .FirstOrDefault(r => r.CharacterId == snapshot.PlayerId && r.EventId == snapshot.EventId && r.Date >= snapshot.Date)
                    ?.ChosenOption;
            }

            TimeMachine.Spend(snapshot);
            World = SaveGame.ReadSnapshot(Content, snapshot.Data, out int journalRead);

            // La tanda del período que se borra ya no cuenta.
            MomentsInBatch = 0;
            ExpiredInBatch = Array.Empty<string>();
            _expiredMoments.Clear();
            _chosenInBatch.Clear();
            PeriodWeeks = 0;
            PeriodJustClosed = false;
            _journalRead = journalRead;
            PendingEvent? again = Pending;
            if (previous.HasValue && again != null && again.EventId == snapshot.EventId)
            {
                TimeMachine.RememberChoice(again.EventId, again.CharacterId, again.Date, previous.Value);
            }

            World.WriteJournal(World.PlayerId, previous.HasValue ? JournalIntuitionDecision : JournalIntuition);
        }

        /// <summary>
        /// Si en este momento se puede ofrecer volver al pasado: solo cuando no hay una decisión
        /// esperando. Frente a una decisión el jugador solo decide.
        /// </summary>
        public bool CanGoBackNow => Pending == null;

        /// <summary>Diario al volver al pasado.</summary>
        public const string JournalIntuition = "diario.intuicion";

        /// <summary>Diario al volver a una decisión que ya se había tomado.</summary>
        public const string JournalIntuitionDecision = "diario.intuicion_decision";

        /// <summary>
        /// Saca las fotos que faltan: al empezar la etapa de la vida en que va el
        /// jugador y antes de una decisión de día clave que espera respuesta.
        /// </summary>
        private void TakeSnapshots() => TakeSnapshots(false);

        private void TakeSnapshots(bool stageOnly)
        {
            Character player = World.Player;
            if (!TimeMachine.Enabled || !player.IsAlive)
            {
                return;
            }

            int age = player.AgeInYears(World.Date);
            string stage = LifeStages.StageAt(age);
            if (!TimeMachine.HasStageSnapshot(player.Id, stage))
            {
                TimeMachine.Add(NewSnapshot(SnapshotKind.StageStart, age, stage, null));
            }

            PendingEvent? pending = stageOnly ? null : Pending;
            if (pending != null && Content.GetEvent(pending.EventId).KeyDay && !TimeMachine.HasDecisionSnapshot(pending, World.Date))
            {
                TimeMachine.Add(NewSnapshot(SnapshotKind.BeforeDecision, age, stage, pending.EventId));
            }
        }

        private WorldSnapshot NewSnapshot(SnapshotKind kind, int age, string stage, string? eventId) =>
            new WorldSnapshot(TimeMachine.NextSnapshotId, kind, World.Date, World.PlayerId, age, stage, eventId, SaveGame.SnapshotBytes(World, _journalRead));

        /// <summary>
        /// Si el jugador puede terminar su vida ahora: está vivo y no hay una decisión esperando
        /// (frente a una decisión, primero se decide).
        /// </summary>
        public bool CanEndLife => World.Player.IsAlive && Pending == null;

        /// <summary>Causa de muerte cuando el jugador decide terminar su vida desde Pausa: sin enfermedad ni accidente.</summary>
        public const string CauseEndedLife = "causa.fin_de_vida";

        /// <summary>
        /// Terminar esta vida (Isaias, 21-12-2026, como With Life): el jugador muere aquí, sin causa ni
        /// enfermedad, y no se simula el resto. Lo que deja se reparte como en cualquier muerte
        /// (herencia, pareja, duelo de su gente). Después elige: seguir con un hijo
        /// (<see cref="ContinueWith"/>), empezar otra vida o volver al pasado con una carga.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si ya murió o hay una decisión pendiente.</exception>
        public void EndLife()
        {
            if (!CanEndLife)
            {
                throw new InvalidOperationException("Solo se termina una vida con el jugador vivo y sin una decisión pendiente.");
            }

            Character player = World.Player;
            player.Die(World.Date, CauseEndedLife);
            Economy.InheritanceSettlement.Settle(World, Content, player);
            if (player.PartnerId.HasValue)
            {
                FamilyFactory.EndPartnership(World, player, breakUp: false);
            }

            foreach (PendingEvent card in World.Cards.Where(p => p.CharacterId == player.Id).ToList())
            {
                World.RemoveCard(card);
            }

            World.WriteJournal(player.Id, "diario.muerte");
        }

        /// <summary>
        /// Los hijos vivos con quienes se puede seguir jugando cuando el jugador
        /// muere (del mayor al menor). Vacío mientras el jugador vive.
        /// </summary>
        public IReadOnlyList<Character> Heirs =>
            World.Player.IsAlive
                ? Array.Empty<Character>()
                : World.ChildrenOf(World.PlayerId).Where(c => c.IsAlive).ToList();

        /// <summary>La partida terminó: el jugador murió y no tiene hijos vivos.</summary>
        public bool IsOver => !World.Player.IsAlive && Heirs.Count == 0;

        /// <summary>
        /// Legado: el jugador murió y se sigue jugando con uno de sus hijos, en el
        /// mismo mundo. Las semillas heredables pasan al hijo; las demás siguen vivas
        /// a través de sus testigos.
        /// </summary>
        public void ContinueWith(int heirId)
        {
            Character deceased = World.Player;
            if (deceased.IsAlive)
            {
                throw new InvalidOperationException("El jugador sigue vivo: todavía no hay legado.");
            }

            Character heir = Heirs.FirstOrDefault(c => c.Id == heirId)
                ?? throw new InvalidOperationException($"El personaje {heirId} no es un hijo vivo del jugador.");

            foreach (PendingEvent pending in World.PendingEvents.Where(p => p.CharacterId == deceased.Id).ToList())
            {
                World.RemovePendingEvent(pending);
            }

            foreach (PendingEvent card in World.Cards.Where(p => p.CharacterId == deceased.Id).ToList())
            {
                World.RemoveCard(card);
            }

            World.Seeds.PassToHeir(deceased.Id, heir.Id);
            GivePriorLife(heir);
            World.SetPlayer(heir.Id);
            World.WriteJournal(heir.Id, deceased.Gender == Gender.Female ? "diario.muerte_madre" : "diario.muerte_padre");
            World.WriteJournal(heir.Id, "diario.legado");
            TimeMachine.StartNewGeneration();
            RefillTimeMachine();
            TakeSnapshots();
        }

        /// <summary>Da por vivido lo que su país dice para su edad (campo vida_previa).</summary>
        private void GivePriorLife(Character heir)
        {
            if (heir.Residence == null)
            {
                return;
            }

            int age = heir.AgeInYears(World.Date);
            foreach (PriorLifeDefinition prior in Content.GetCountry(heir.Residence.CountryId).PriorLife.Where(p => p.Age <= age))
            {
                foreach (string flag in prior.Flags)
                {
                    heir.SetFlag(flag);
                }

                if (prior.Housing != null && heir.Lease == null)
                {
                    Economy.HousingRules.AssumeLease(World, Content, heir, prior.Housing);
                }

                if (prior.GroceryBasket != null && heir.GroceryBasketId == null)
                {
                    heir.GroceryBasketId = prior.GroceryBasket;
                }
            }
        }

        /// <summary>Responde el evento pendiente con una de sus opciones disponibles.</summary>
        public void Choose(int optionIndex)
        {
            PendingEvent pending = Pending ?? throw new InvalidOperationException("No hay un evento pendiente.");
            Events.Choose(World, pending, optionIndex);
            if (MomentsInBatch > 0)
            {
                _chosenInBatch.Add(new BatchChoice(pending.EventId, optionIndex, pending.Date, pending.PersonId));
            }

            if (MomentsInBatch > 0)
            {
                ExpireWhatNoLongerFits();
            }

            ContinueCall();
            ContinueMoment(pending, optionIndex);
            TakeSnapshots();
            StartWorkMonth();
        }

        /// <summary>
        /// JD2a: si la opción elegida "sigue" con otro momento (el anillo, cómo, dónde, la respuesta), se
        /// vive ahora mismo, antes que lo que espere del período.
        /// </summary>
        private void ContinueMoment(PendingEvent chosen, int optionIndex)
        {
            foreach (string next in Content.GetEvent(chosen.EventId).Options[optionIndex].Next)
            {
                int waiting = MomentsWaiting;
                if (Events.StartNow(World, next, beforeOthers: true))
                {
                    if (MomentsWaiting > waiting && MomentsInBatch > 0)
                    {
                        MomentsInBatch++;
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// D15-3e: si la llamada sigue con una oferta abierta, lo que viene se vive en la misma
        /// llamada (la oferta o la respuesta a pedir más sueldo), con el tiempo parado.
        /// </summary>
        private void ContinueCall()
        {
            // D15-3f: lo mismo en la oficina: la oferta en persona sigue en el mismo minuto.
            string? next = Economy.JobCallRules.NextCallEvent(World.Player) ?? Economy.JobMeetingRules.NextEvent(World.Player);
            // Si esperan otros momentos del período, la llamada igual sigue primero.
            if (next != null && (Pending == null || !Economy.JobCallRules.CallEvents.Contains(Pending.EventId)))
            {
                int waiting = MomentsWaiting;
                if (Events.StartNow(World, next, beforeOthers: true) && MomentsWaiting > waiting && MomentsInBatch > 0)
                {
                    MomentsInBatch++;
                }
            }
        }

        /// <summary>
        /// Responde el evento pendiente y deja una regla propia: si vuelve a pasar (este
        /// evento o uno de su grupo, como "cuando hay prueba"), se elige lo mismo sin preguntar.
        /// Reemplaza la regla que hubiera para lo mismo.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si este evento no admite regla (un día clave o un error que vuelve).</exception>
        public void ChooseAlways(int optionIndex)
        {
            PendingEvent pending = Pending ?? throw new InvalidOperationException("No hay un evento pendiente.");
            EventDefinition definition = Content.GetEvent(pending.EventId);
            if (!definition.AllowsOwnRule)
            {
                throw new InvalidOperationException("Este momento se vive cada vez: no admite regla.");
            }

            if (!pending.AvailableOptions.Contains(optionIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(optionIndex), "Esa opción no está disponible.");
            }

            List<OwnRule> rules = World.Player.OwnRules;
            rules.RemoveAll(r => r.Key == definition.RuleKey);
            rules.Add(new OwnRule(definition.RuleKey, definition.Options[optionIndex].RuleKey));
            Choose(optionIndex);
        }

        /// <summary>Borra una regla propia: la próxima vez se vuelve a preguntar.</summary>
        public void RemoveRule(string key) => World.Player.OwnRules.RemoveAll(r => r.Key == key);

        /// <summary>
        /// La cara de una persona (se arma y se guarda la primera vez que se pide, siempre
        /// igual: sale de sus papás y del azar de la partida). Ver <see cref="FaceRules"/>.
        /// </summary>
        public Face FaceOf(Character person) => FaceRules.Ensure(World, Content, person);

        /// <summary>Si el jugador puede armar su cara pieza por pieza (primera vida, recién empieza).</summary>
        public bool CanChooseFace => FaceRules.CanChooseFeatures(World);

        /// <summary>El jugador arma su cara pieza por pieza; sus papás y hermanos se arman para calzar.</summary>
        public void ChooseFace(Face face) => FaceRules.ChooseFeatures(World, Content, face);

        /// <summary>El jugador elige peinado, barba y lentes (null: los lentes según su vista).</summary>
        public void ChooseFaceStyle(HairStyle hair, BeardStyle beard, bool? glasses) =>
            FaceRules.ChooseStyle(World, Content, hair, beard, glasses);

        /// <summary>Una cara al azar para el botón "Al azar" del editor (cada <paramref name="roll"/>, otra).</summary>
        public Face RandomFace(int roll) => FaceRules.RandomFace(World, Content, roll);

        /// <summary>Marca (o desmarca) con destacador algo que quiere: lo persigue.</summary>
        public void HighlightWish(int index, bool highlighted)
        {
            List<Wish> wishes = World.Player.Wishes;
            if (index < 0 || index >= wishes.Count || wishes[index].State != WishState.Open)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Eso ya no es algo que quiera ahora.");
            }

            wishes[index].Highlighted = highlighted;
        }

        /// <summary>Los momentos que el jugador puede pedir ahora (pedir un aumento, tomar vacaciones...).</summary>
        public IReadOnlyList<Content.EventDefinition> Requestable() => Events.Requestable(World);

        /// <summary>El jugador pide un momento con su botón: si se puede, queda pendiente ahora. Devuelve si pasó.</summary>
        public bool Request(string eventId) => Events.Request(World, eventId);

        /// <summary>
        /// El jugador se pone con la tarea del mes sin esperar el plazo (D16c, parte 3): se abre su momento y elige
        /// cómo hacerla, con las mismas reglas de siempre. Devuelve si se abrió.
        /// </summary>
        public bool StartWorkTask()
        {
            Work.WorkTask? task = Pending == null ? Work.WorkTaskRules.Next(World.Player) : null;
            Content.EventDefinition? moment = task == null ? null : Work.WorkTaskRules.MomentOf(Content, task.Id);
            if (moment == null)
            {
                return false;
            }

            int due = task!.DueWeek;
            task.DueWeek = Math.Min(due, World.Date.TotalWeeks);
            bool started = Events.StartNow(World, moment.Id);
            if (!started)
            {
                task.DueWeek = due;
            }

            return started;
        }

        /// <summary>Los momentos que el jugador puede pedir ahora con esa persona (recomendarla, arrendar juntos...).</summary>
        public IReadOnlyList<Content.EventDefinition> RequestableWith(int personId) => Events.RequestableWith(World, personId);

        /// <summary>El jugador pide un momento con esa persona: si se puede, queda pendiente ahora. Devuelve si pasó.</summary>
        public bool Request(string eventId, int personId) => Events.Request(World, eventId, personId);

        /// <summary>
        /// El jugador pide abrir su cuenta en ese banco desde la pantalla del banco (D6-1c): si
        /// cumple, se abre al tiro; si no, el banco dice que no y queda en el diario. Devuelve el
        /// motivo del rechazo (o <see cref="Economy.BankRules.Refusal.None"/> si se abrió).
        /// </summary>
        public Economy.BankRules.Refusal OpenAccount(string bankId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            Content.BanksDefinition banks = Economy.BankRules.BanksFor(Content, World.Player)
                ?? throw new InvalidOperationException("En el país donde vive no hay bancos.");
            Content.BankDefinition bank = banks.Bank(bankId) ?? throw new ArgumentException($"El banco {bankId} no existe en su país.", nameof(bankId));
            Economy.BankRules.Refusal refusal = Economy.BankRules.Check(World, banks, bank, World.Player);
            Economy.BankRules.Open(World, Content, World.Player, bankId);
            return refusal;
        }

        /// <summary>
        /// El jugador simula un crédito de consumo en su banco (D6-2b): no cambia nada. Null si no
        /// tiene cuenta o su país no tiene el crédito cargado.
        /// </summary>
        public Economy.LoanQuote? QuoteLoan(decimal amount, int months) =>
            Economy.ConsumerLoanRules.Quote(World, Content, World.Player, amount, months);

        /// <summary>
        /// El jugador pide el crédito de consumo (D6-2b): si el banco dice que sí, la plata llega al
        /// tiro a su cuenta y la cuota se cobra desde el mes siguiente. Devuelve lo que contestó.
        /// </summary>
        public Economy.LoanQuote TakeLoan(decimal amount, int months)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            return Economy.ConsumerLoanRules.Take(World, Content, World.Player, amount, months);
        }

        /// <summary>El jugador adelanta una parte de su crédito de consumo, o lo paga entero; null si ya no se puede.</summary>
        public Economy.LoanPrepayment? PrepayLoan(decimal amount)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            return Economy.LoanPrepaymentRules.Pay(World, Content, World.Player, amount);
        }

        /// <summary>Lo que contestaría tu banco por cada tarjeta de crédito que da (D6-2c). No cambia nada.</summary>
        public IReadOnlyList<CardOffer>? CardOffers() =>
            Economy.CreditCardRules.Offers(World, Content, World.Player);

        /// <summary>
        /// El jugador pide una tarjeta de crédito (D6-2c): si el banco dice que sí, queda en su cuenta
        /// con su cupo. Devuelve lo que contestó.
        /// </summary>
        public CardOffer RequestCard(string cardId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            return Economy.CreditCardRules.Request(World, Content, World.Player, cardId);
        }

        /// <summary>El jugador miró los avisos de la app del banco en su celular.</summary>
        public void ReadBankNotices() => World.Player.Account?.ReadNotices();

        /// <summary>
        /// El jugador abre un correo de su bandeja (la posición en
        /// <see cref="MailAccount.Messages"/>): queda leído. Leer no cambia la vida;
        /// lo que importa del correo ya pasó o lo pregunta un evento.
        /// </summary>
        public void ReadMail(int index)
        {
            MailAccount mail = World.Player.Mail ?? throw new InvalidOperationException("El jugador no tiene correo.");
            mail.MarkRead(index);
        }

        /// <summary>
        /// El jugador hace algo con el tiempo parado (una acción de acciones/, con esa persona si la
        /// acción es con alguien): gasta tardes libres del mes y cambia lo que dice, al tiro.
        /// Devuelve lo que cambió de verdad.
        /// </summary>
        public Life.ActionOutcome DoAction(string actionId, int? personId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            return Life.ActionRules.Do(World, Content, World.Player, actionId, personId);
        }

        /// <summary>
        /// El jugador entra a un lugar de salud (D8-1b): conoce a sus médicos, que nacen la primera vez.
        /// Devuelve los médicos del lugar, uno por puesto.
        /// </summary>
        public IReadOnlyList<Character> EnterHealthPlace(string placeId) =>
            Health.HealthPlaceRules.Enter(World, Content, World.Player, placeId);

        /// <summary>El jugador pide una hora médica con ese médico (D8-1b): gasta una tarde libre de este mes.</summary>
        public void BookAppointment(string placeId, int doctorId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            Health.HealthPlaceRules.Book(World, Content, World.Player, placeId, doctorId);
        }

        /// <summary>El jugador compra una ayuda técnica para su invalidez, nueva o usada (D8-3b parte 3).</summary>
        public void BuyDisabilityAid(string aidId, bool used)
        {
            RequireNoPending();
            Health.DisabilityAidRules.Buy(World, Content, World.Player, aidId, used);
        }

        /// <summary>
        /// El jugador compra el remedio de su última receta de ese diagnóstico en esa forma (D8-E1c):
        /// bioequivalente, de marca o en la farmacia popular.
        /// </summary>
        public void BuyMedicine(string diagnosisId, string formId)
        {
            RequireNoPending();
            Health.MedicalEntry entry = World.Player.MedicalRecord.LastOrDefault(e => e.DiagnosisId == diagnosisId)
                ?? throw new InvalidOperationException($"La ficha no tiene {diagnosisId}.");
            Health.MedicineRules.Buy(World, Content, World.Player, entry, formId);
        }

        /// <summary>El jugador postula una ayuda técnica a la ayuda del Estado (D8-3b parte 3).</summary>
        public void ApplyDisabilityAid(string aidId)
        {
            RequireNoPending();
            Health.DisabilityAidRules.Apply(World, Content, World.Player, aidId);
        }

        /// <summary>Piden hora para los exámenes de fertilidad desde Salud (D8-5c), después de un año buscando.</summary>
        public void AskFertilityExams()
        {
            RequireNoPending();
            Health.FertilityTreatmentRules.AskExams(World, Content, World.Player);
        }

        /// <summary>Empiezan un camino de tratamiento desde Salud (D8-5c): pagan el primer intento al decidirlo.</summary>
        public void StartFertilityTreatment(string pathId)
        {
            RequireNoPending();
            FertilityPathDefinition path = Health.FertilityTreatmentRules.AllPaths(World, Content, World.Player).FirstOrDefault(p => p.Id == pathId)
                ?? throw new InvalidOperationException($"El camino {pathId} no es para esta pareja.");
            if (!Health.FertilityTreatmentRules.CanChoosePath(World, World.Player))
            {
                throw new InvalidOperationException("Todavía no pueden elegir un camino: primero van los exámenes, y no puede haber otro en curso.");
            }

            if (World.Player.Money < Health.FertilityTreatmentRules.AttemptCost(World, World.Player, path))
            {
                throw new InvalidOperationException($"No le alcanza para un intento de {pathId}.");
            }

            Health.FertilityTreatmentRules.Start(World, Content, World.Player, pathId);
        }

        /// <summary>Dejan el tratamiento en curso desde Salud; pueden seguir buscando por su cuenta.</summary>
        public void StopFertilityTreatment()
        {
            RequireNoPending();
            World.Player.SetFlag(Health.FertilityTreatmentRules.NoTreatmentFlag);
            Health.FertilityTreatmentRules.Stop(World, World.Player);
        }

        /// <summary>El jugador empieza su terapia desde Salud (D8-4b), si su médica lo derivó y no eligió en el momento.</summary>
        public void StartTherapy(string formId)
        {
            RequireNoPending();
            Health.TherapyRules.Start(World, Content, World.Player, formId);
        }

        /// <summary>El jugador se cambia a la psicóloga de otra forma (D8-4b, idea 76): lo avanzado sigue.</summary>
        public void ChangeTherapy(string formId)
        {
            RequireNoPending();
            Health.TherapyRules.Change(World, Content, World.Player, formId);
        }

        /// <summary>El jugador deja su terapia a medias desde Salud (la depresión puede volver).</summary>
        public void QuitTherapy()
        {
            RequireNoPending();
            Health.TherapyRules.Quit(World, World.Player);
        }

        /// <summary>El jugador pide una visita a una casa en venta de la app de casas (D7b-1b): gasta una tarde libre.</summary>
        public void ScheduleHomeVisit(string listingId)
        {
            RequireNoPending();
            Economy.HomeVisitRules.Schedule(World, Content, World.Player, listingId);
        }

        /// <summary>El jugador baja una app de Vitrina (si cumple lo que pide). Ver <see cref="Devices.AppStoreRules"/>.</summary>
        public void DownloadApp(string appId)
        {
            RequireNoPending();
            Devices.AppStoreRules.Download(World, Content, World.Player, appId);
        }

        /// <summary>
        /// El jugador borra una app de su celular desde Vitrina (idea 10 de la parte 3). Si era una
        /// red, empieza su desconexión. Ver <see cref="Devices.AppStoreRules.Uninstall"/>.
        /// </summary>
        public void UninstallApp(string appId)
        {
            RequireNoPending();
            Devices.AppStoreRules.Uninstall(World, Content, World.Player, appId);
        }

        /// <summary>
        /// El jugador tiene control parental y quiere bajar una app: se abre la carta para pedirle
        /// permiso a su mamá o su papá (<see cref="Devices.AppStoreRules.PermissionEventId"/>). Devuelve si se abrió.
        /// </summary>
        public bool AskParentForApp(string appId)
        {
            RequireNoPending();
            Devices.AppStoreRules.AskPermission(World, Content, World.Player, appId);
            if (Events.StartNow(World, Devices.AppStoreRules.PermissionEventId))
            {
                return true;
            }

            Devices.AppStoreRules.ForgetPermission(World.Player);
            return false;
        }

        /// <summary>
        /// El jugador baja la app falsa que aparece en Vitrina (idea 4): se abre al tiro la carta que le pide su
        /// RUT y su clave. Devuelve si se abrió.
        /// </summary>
        public bool DownloadFakeApp(string appId)
        {
            RequireNoPending();
            Devices.AppStoreRules.DownloadFake(World, Content, World.Player, appId);
            if (Events.StartNow(World, Devices.AppStoreRules.FakeEventId))
            {
                return true;
            }

            Devices.AppStoreRules.ForgetFake(World.Player);
            return false;
        }

        /// <summary>
        /// El jugador abre por primera vez una app que pide permisos (idea 5): se abre la carta de los permisos.
        /// Devuelve si se abrió (si no, la app se abre normal).
        /// </summary>
        public bool AskAppPermissions(string appId)
        {
            if (Pending != null || !Devices.AppStoreRules.NeedsAppPermissions(Content, World.Player, appId))
            {
                return false;
            }

            Devices.AppStoreRules.AskAppPermissions(Content, World.Player, appId);
            if (Events.StartNow(World, Devices.AppStoreRules.PermissionsEventId))
            {
                return true;
            }

            Devices.AppStoreRules.ForgetAppPermissions(World.Player);
            return false;
        }

        /// <summary>El jugador cierra la franja "Mejor en la app" de la página web del portal de empleo: no vuelve a salir.</summary>
        public void CloseJobPortalWebBanner()
        {
            World.Player.SetFlag(Economy.JobPortalRules.WebBannerClosedFlag);
        }

        /// <summary>
        /// El jugador quiere bajar una app sin tener la edad: se abre la carta al centro
        /// (<see cref="Devices.AppStoreRules.LieEventId"/>) para que decida si miente. Devuelve si se abrió.
        /// </summary>
        public bool AskToLieForApp(string appId)
        {
            RequireNoPending();
            Devices.AppStoreRules.Ask(World, Content, World.Player, appId);
            if (Events.StartNow(World, Devices.AppStoreRules.LieEventId))
            {
                return true;
            }

            Devices.AppStoreRules.ForgetAsked(World.Player);
            return false;
        }

        /// <summary>El jugador se queda con la casa que ya vio (D7b-1b).</summary>
        public void ChooseHome()
        {
            RequireNoPending();
            Economy.HomeVisitRules.Choose(World.Player);
        }

        /// <summary>El jugador ofrece menos por la casa que ya vio (D7b-1b): el dueño contesta en días.</summary>
        public void OfferForHome()
        {
            RequireNoPending();
            Economy.HomeVisitRules.Offer(World, Content, World.Player);
        }

        /// <summary>El jugador deja la casa que estaba viendo (D7b-1b).</summary>
        public void KeepLookingForHome()
        {
            RequireNoPending();
            Economy.HomeVisitRules.KeepLooking(World.Player);
        }

        /// <summary>
        /// El jugador se echa atrás con la casa cuyos papeles está haciendo (D7b-2): pierde la garantía
        /// de la promesa salvo que el problema sea de los dueños.
        /// </summary>
        public void DesistHome()
        {
            RequireNoPending();
            Economy.PaperworkRules.Desist(World, Content, World.Player);
        }

        /// <summary>
        /// El jugador le avisa a su arrendador que se va porque compró casa (D7b-2a-3): desde hoy corren
        /// los meses de aviso que pide el contrato.
        /// </summary>
        public void GiveLeaseNotice()
        {
            RequireNoPending();
            Economy.HomeKeysRules.GiveNotice(World, Content, World.Player);
        }

        /// <summary>El jugador paga al contado la casa que eligió (D7b-1c).</summary>
        public void PayHomeCash()
        {
            RequireNoPending();
            Economy.MortgageRules.PayCash(World, Content, World.Player);
        }

        /// <summary>
        /// El jugador pide la preaprobación del crédito de la casa que eligió, con ese pie y esos años, a
        /// todos los bancos que no le han dicho que sí (D7b-1c). Cada uno contesta en días por correo.
        /// </summary>
        public void RequestMortgage(double downShare, int years)
        {
            RequireNoPending();
            Character player = World.Player;
            var banks = Economy.MortgageRules.Banks(Content, player)
                .Select(b => b.BankId)
                .Where(id => Economy.MortgageRules.RequestTo(player, id) is not Economy.MortgageRequest request || (request.Result != null && request.Result != Economy.MortgageRules.Approved))
                .ToList();
            Economy.MortgageRules.Request(World, Content, player, downShare, years, banks);
        }

        /// <summary>El jugador le pregunta a su pareja si firma con él el crédito de la casa (D7b-1d-4); contesta por Mensajito.</summary>
        public void AskMortgagePartner()
        {
            RequireNoPending();
            Economy.PartnerLoanRules.Ask(World, Content, World.Player);
        }

        /// <summary>El jugador suma (o deja de sumar) a su pareja, que ya aceptó firmar, al crédito de la casa (D7b-1d-4).</summary>
        public void SetMortgagePartner(bool withPartner)
        {
            RequireNoPending();
            Economy.PartnerLoanRules.SetWithPartner(World, Content, World.Player, withPartner);
        }

        /// <summary>El jugador sigue con el crédito que le preaprobó ese banco (D7b-1c).</summary>
        public void AcceptMortgage(string bankId)
        {
            RequireNoPending();
            Economy.MortgageRules.Accept(World, Content, World.Player, bankId);
        }

        /// <summary>
        /// El jugador le pide a alguien de su familia esa parte de lo que le falta para el pie de la casa
        /// que eligió (D7b-1c2: todo, la mitad o un cuarto), con ese pie y esos años. Le contesta por
        /// Mensajito en días.
        /// </summary>
        public void AskFamilyForDownPayment(int personId, double share, double downShare, int years)
        {
            RequireNoPending();
            Character player = World.Player;
            decimal shortfall = Economy.DownPaymentHelpRules.Shortfall(World, Content, player, downShare, years);
            Economy.DownPaymentHelpRules.Ask(World, Content, player, personId, shortfall, share);
        }

        /// <summary>El jugador abre una meta de ahorro por lo que le falta para el pie (D7b-1c2).</summary>
        public void SaveForDownPayment(double downShare, int years)
        {
            RequireNoPending();
            Character player = World.Player;
            decimal shortfall = Economy.DownPaymentHelpRules.Shortfall(World, Content, player, downShare, years);
            Economy.DownPaymentHelpRules.Save(World, Content, player, shortfall);
        }

        private void RequireNoPending()
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }
        }

        /// <summary>
        /// El jugador postula a un aviso del portal de empleo de su celular (D15-3d). Si lo
        /// llaman al minuto, el correo del llamado llega enseguida y la entrevista queda pendiente.
        /// </summary>
        public Economy.JobApplication ApplyToPosting(string postingId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            Economy.JobApplication application = Economy.JobPortalRules.Apply(World, Content, World.Player, postingId);
            Devices.MailSystem.Deliver(World, Content);

            // D15-3e: si llaman al minuto, el celular suena ahora mismo.
            if (Economy.JobCallRules.Ringing(World.Player))
            {
                Events.StartNow(World, Economy.JobCallRules.CallEventId);
            }

            return application;
        }

        /// <summary>D15-3e: si el celular está sonando (o devolviste la llamada): hay que contestar o cortar.</summary>
        public bool CallRinging => Pending?.EventId == Economy.JobCallRules.CallEventId && Economy.JobCallRules.Ringing(World.Player);

        /// <summary>Las tres preguntas de la llamada que contestó (D15-3e); null si no está en una.</summary>
        public Economy.JobCallInterview? CallInterview { get; private set; }

        /// <summary>
        /// Contesta la llamada que suena (D15-3e): el tiempo sigue parado y quien llama hace tres
        /// preguntas (<see cref="AnswerCallQuestion"/>) hasta <see cref="FinishCall"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si no está sonando el celular.</exception>
        public Economy.JobCallInterview StartCall()
        {
            if (!CallRinging)
            {
                throw new InvalidOperationException("No está sonando el celular.");
            }

            CallInterview = Economy.JobCallRules.StartInterview(World, Content, World.Player);
            return CallInterview;
        }

        /// <summary>Responde la pregunta que va de la llamada (la posición entre las respuestas que ve).</summary>
        public void AnswerCallQuestion(int position)
        {
            Economy.JobCallInterview interview = CallInterview ?? throw new InvalidOperationException("No está en una llamada.");
            Economy.JobCallRules.Answer(World, World.Player, interview, position);
        }

        /// <summary>
        /// Termina las preguntas y responde el momento de la llamada con "contestar": la entrevista
        /// se resuelve con lo que respondió. Si le ofrecen la pega, la oferta queda pendiente en la
        /// misma llamada (<see cref="Pending"/>).
        /// </summary>
        public Economy.JobCallOutcome FinishCall()
        {
            Economy.JobCallInterview interview = CallInterview ?? throw new InvalidOperationException("No está en una llamada.");
            int option = CallOption(Economy.JobCallRules.AnswerOptionKey) ?? throw new InvalidOperationException("No está sonando el celular.");
            Economy.JobCallRules.Finish(World.Player, interview);
            CallInterview = null;
            Choose(option);
            Character player = World.Player;
            if (player.JobSearch?.Stage == Economy.JobSearchStage.Offer)
            {
                return Economy.JobCallOutcome.Offer;
            }

            if (Economy.JobMeetingRules.HasMeeting(player))
            {
                return Economy.JobCallOutcome.Meeting;
            }

            return player.JobSearch == null && player.Job != null ? Economy.JobCallOutcome.Hired : Economy.JobCallOutcome.Rejected;
        }

        /// <summary>Corta la llamada que suena (D15-3e): queda perdida y te dejan un mensaje.</summary>
        public void HangUpCall()
        {
            CallInterview = null;
            int option = CallOption(Economy.JobCallRules.HangUpOptionKey) ?? throw new InvalidOperationException("No está sonando el celular.");
            Choose(option);
        }

        /// <summary>
        /// Devuelve la llamada perdida desde la app Llamadas (D15-3e): la llamada vuelve a sonar
        /// ahora (para contestarla con <see cref="StartCall"/>). Devuelve si se pudo.
        /// </summary>
        public bool CallBack()
        {
            if (Pending != null || !Economy.JobCallRules.CanCallBack(World, World.Player))
            {
                return false;
            }

            Economy.JobCallRules.CallBack(World, World.Player);
            return Events.StartNow(World, Economy.JobCallRules.CallEventId);
        }

        /// <summary>La opción del momento de la llamada con ese texto; null si no está sonando.</summary>
        private int? CallOption(string textKey) => OptionOf(Economy.JobCallRules.CallEventId, textKey);

        /// <summary>D15-3f: si es el día de la entrevista en la oficina (el momento de ir o faltar está pendiente).</summary>
        public bool MeetingDue => Pending?.EventId == Economy.JobMeetingRules.MeetingEventId && Economy.JobMeetingRules.Due(World, World.Player);

        /// <summary>Las tres preguntas de la entrevista en la oficina (D15-3f); null si no está en una.</summary>
        public Economy.JobCallInterview? MeetingInterview { get; private set; }

        /// <summary>
        /// Entra a la sala de reuniones (D15-3f): el tiempo sigue parado y quien te entrevista hace
        /// tres preguntas (<see cref="AnswerMeetingQuestion"/>) hasta <see cref="FinishMeeting"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si no es el día de la entrevista.</exception>
        public Economy.JobCallInterview StartMeeting()
        {
            if (!MeetingDue)
            {
                throw new InvalidOperationException("Hoy no tiene una entrevista en persona.");
            }

            MeetingInterview = Economy.JobMeetingRules.StartInterview(World, Content, World.Player);
            return MeetingInterview;
        }

        /// <summary>Responde la pregunta que va de la entrevista en la oficina.</summary>
        public void AnswerMeetingQuestion(int position)
        {
            Economy.JobCallInterview interview = MeetingInterview ?? throw new InvalidOperationException("No está en una entrevista.");
            Economy.JobMeetingRules.Answer(interview, position);
        }

        /// <summary>
        /// Termina las preguntas y responde el momento de la cita con "ir": la entrevista se
        /// resuelve con lo que respondió. Si te ofrecen la pega en persona, la oferta queda pendiente
        /// en la misma sala (<see cref="Pending"/>); si es por correo, llega la semana siguiente.
        /// Devuelve si quedó.
        /// </summary>
        public bool FinishMeeting()
        {
            Economy.JobCallInterview interview = MeetingInterview ?? throw new InvalidOperationException("No está en una entrevista.");
            int option = OptionOf(Economy.JobMeetingRules.MeetingEventId, Economy.JobMeetingRules.GoOptionKey)
                ?? throw new InvalidOperationException("Hoy no tiene una entrevista en persona.");
            Economy.JobMeetingRules.Finish(World.Player, interview);
            MeetingInterview = null;
            Choose(option);
            return World.Player.JobSearch?.Stage == Economy.JobSearchStage.Offer;
        }

        /// <summary>No va a la entrevista en la oficina (D15-3f): la empresa sigue con otra persona.</summary>
        public void MissMeeting()
        {
            MeetingInterview = null;
            int option = OptionOf(Economy.JobMeetingRules.MeetingEventId, Economy.JobMeetingRules.MissOptionKey)
                ?? throw new InvalidOperationException("Hoy no tiene una entrevista en persona.");
            Choose(option);
        }

        /// <summary>La opción de ese momento pendiente con ese texto; null si el pendiente es otro o no la tiene.</summary>
        private int? OptionOf(string eventId, string textKey)
        {
            PendingEvent? pending = Pending;
            if (pending == null || pending.EventId != eventId)
            {
                return null;
            }

            EventDefinition definition = Content.GetEvent(pending.EventId);
            foreach (int index in pending.AvailableOptions)
            {
                if (definition.Options[index].TextKey == textKey)
                {
                    return index;
                }
            }

            return null;
        }

        /// <summary>La tarde de estudio que va (D5a); null si no está estudiando.</summary>
        public Education.StudySession? Study { get; private set; }

        /// <summary>
        /// El jugador se pone a estudiar un ramo con el tiempo parado (D5a): solo, con alguien de
        /// su curso o con su profe jefe. Gasta una tarde libre y le toca leer el texto breve y
        /// responder tres preguntas (<see cref="AnswerStudy"/>), hasta <see cref="FinishStudy"/>.
        /// </summary>
        public Education.StudySession StartStudy(string subjectId, int? companionId, bool withTeacher)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            if (Study != null && !Study.Finished)
            {
                FinishStudy();
            }

            Study = Education.StudyRules.Start(World, Content, World.Player, subjectId, companionId, withTeacher);
            return Study;
        }

        /// <summary>Responde la pregunta que va de la tarde de estudio (la posición entre las alternativas que ve).</summary>
        public Education.StudyAnswer AnswerStudy(int position)
        {
            Education.StudySession study = Study ?? throw new InvalidOperationException("No está estudiando.");
            return Education.StudyRules.Answer(World.Player, study, position);
        }

        /// <summary>Termina la tarde de estudio y cuenta cómo le fue y lo demás que cambió.</summary>
        public Education.StudyOutcome FinishStudy()
        {
            Education.StudySession study = Study ?? throw new InvalidOperationException("No está estudiando.");
            Education.StudyOutcome outcome = Education.StudyRules.Finish(World, World.Player, study);
            return outcome;
        }

        /// <summary>Las preguntas de la tarea de la pega que está resolviendo con lo que sabe (D5b2); null si no.</summary>
        public Work.WorkQuiz? TaskQuiz { get; private set; }

        /// <summary>
        /// Elige resolver con lo que sabe la tarea del momento pendiente (la opción
        /// <see cref="Work.WorkTaskRules.KnowOptionKey"/>): el tiempo sigue parado y le tocan tres
        /// preguntas (<see cref="AnswerTaskQuiz"/>) hasta <see cref="FinishTaskQuiz"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Si el momento pendiente no ofrece resolverla con lo que sabe.</exception>
        public Work.WorkQuiz StartTaskQuiz()
        {
            if (KnowOption() == null)
            {
                throw new InvalidOperationException("El momento pendiente no se resuelve con preguntas.");
            }

            TaskQuiz = Work.WorkTaskRules.StartQuiz(World, Content, World.Player);
            return TaskQuiz;
        }

        /// <summary>Responde la pregunta que va de la tarea (la posición entre las alternativas que ve).</summary>
        public Education.StudyAnswer AnswerTaskQuiz(int position)
        {
            Work.WorkQuiz quiz = TaskQuiz ?? throw new InvalidOperationException("No está resolviendo una tarea.");
            return Work.WorkTaskRules.Answer(quiz, position);
        }

        /// <summary>
        /// Termina las preguntas (las que no respondió cuentan como malas) y responde el momento
        /// con esa opción: la tarea sale según los aciertos. Devuelve cuánto cambió cómo lo ve su jefa.
        /// </summary>
        public int FinishTaskQuiz()
        {
            Work.WorkQuiz quiz = TaskQuiz ?? throw new InvalidOperationException("No está resolviendo una tarea.");
            int option = KnowOption() ?? throw new InvalidOperationException("El momento pendiente ya no se resuelve con preguntas.");
            Work.WorkTaskRules.FinishQuiz(World.Player, quiz, World.Date.TotalWeeks);
            TaskQuiz = null;
            int before = World.Player.Job?.Performance ?? 0;
            Choose(option);
            return (World.Player.Job?.Performance ?? 0) - before;
        }

        /// <summary>La opción del momento pendiente que resuelve la tarea con preguntas; null si no hay.</summary>
        private int? KnowOption()
        {
            PendingEvent? pending = Pending;
            if (pending == null)
            {
                return null;
            }

            EventDefinition definition = Content.GetEvent(pending.EventId);
            foreach (int index in pending.AvailableOptions)
            {
                if (definition.Options[index].TextKey == Work.WorkTaskRules.KnowOptionKey)
                {
                    return index;
                }
            }

            return null;
        }

        /// <summary>
        /// El jugador fija (o suelta) su chat con esa persona: va arriba de la lista de Mensajito.
        /// No cambia nada de la vida, así que se puede hacer con el tiempo parado.
        /// </summary>
        public void PinChat(int otherId, bool pin)
        {
            Character other = World.TryGetCharacter(otherId, out Character? found) ? found : throw new InvalidOperationException($"No existe #{otherId}.");
            ChatPins.Pin(World.Player, other, pin);
        }

        /// <summary>El jugador abre su conversación de Mensajito con esa persona: ve todos sus mensajes.</summary>
        public void ReadChat(int otherId)
        {
            ChatInbox chats = World.Player.Chats ?? throw new InvalidOperationException("El jugador no tiene Mensajito.");
            chats.MarkRead(otherId, World.Date);
        }

        /// <summary>
        /// El jugador contesta en Mensajito el mensaje que esa persona espera que le
        /// conteste, con una de sus respuestas (ver <see cref="Presentation.ChatView.Replies"/>).
        /// Lo que contesta cambia lo que la otra persona siente por él.
        /// </summary>
        public void ReplyChat(int otherId, int replyIndex)
        {
            if (Pending != null)
            {
                // Lo que contesta puede cambiar lo que siente esa persona, y con eso las opciones
                // del evento que ya está en pantalla: primero se decide el evento.
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            ChatSystem.Reply(World, Content, World.Player, otherId, replyIndex);
        }

        /// <summary>El jugador abre el grupo de su familia en Mensajito: ya leyó todo.</summary>
        public void ReadFamilyGroup()
        {
            FamilyGroup group = World.Player.Chats?.Family ?? throw new InvalidOperationException("El jugador no tiene el grupo de su familia.");
            FamilyGroupRules.Read(group, World.Date);
        }

        /// <summary>El jugador contesta en el grupo de su familia (o vota en la encuesta) con la respuesta <paramref name="replyIndex"/>.</summary>
        public void ReplyFamilyGroup(int replyIndex)
        {
            EnsureNoPending();
            FamilyGroupRules.Reply(World, Content, World.Player, replyIndex);
        }

        /// <summary>El jugador deja en visto lo que le escribieron en el grupo: quien escribió lo nota.</summary>
        public void LeaveFamilyGroupOnRead()
        {
            EnsureNoPending();
            FamilyGroupRules.LeaveOnRead(World, Content, World.Player);
        }

        /// <summary>El jugador pide en el grupo cambiar el fin de semana con su otro papá. Devuelve si aceptó.</summary>
        public bool AskWeekendSwap(string requestId)
        {
            EnsureNoPending();
            return FamilyGroupRules.AskSwap(World, Content, World.Player, requestId);
        }

        private void EnsureNoPending()
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }
        }

        /// <summary>
        /// El jugador sube a Instante una de sus fotos por subir (ver <see cref="Presentation.InstanteView.Offers"/>),
        /// con uno de sus textos (o -1, sin texto), para "Todos" o solo para su gente. No cambia
        /// nada del momento que esté en pantalla, así que se puede hacer con el tiempo parado.
        /// </summary>
        public void PublishInstant(int offerIndex, int captionIndex, bool isPublic) =>
            InstanteSystem.Publish(World, World.Player, offerIndex, captionIndex, isPublic);

        /// <summary>
        /// Los paquetes de vivencia que compró la persona que juega (por ejemplo
        /// <see cref="MiTuboStudioRules.CreatorPack"/>). Se compran afuera de la vida, sirven para
        /// todas sus vidas y no se guardan en la partida: los pone la tienda del juego al cargarla.
        /// </summary>
        public ISet<string> OwnedPacks { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Deja abiertas en esta vida las compras de la persona que juega (ver <see cref="Store.PurchaseBook.ApplyTo"/>).</summary>
        internal void SetOwnedPacks(IEnumerable<string> productIds)
        {
            OwnedPacks.Clear();
            foreach (string id in productIds)
            {
                OwnedPacks.Add(id);
            }

            RefillTimeMachine();
        }

        /// <summary>Con Volver al pasado comprado, cada generación parte con sus cargas.</summary>
        private void RefillTimeMachine()
        {
            if (OwnedPacks.Contains(Store.StoreCatalog.TimeMachine))
            {
                TimeMachine.RefillForGeneration();
            }
        }

        /// <summary>Si compró el paquete Creador de contenido.</summary>
        public bool OwnsCreatorPack => OwnedPacks.Contains(MiTuboStudioRules.CreatorPack);

        /// <summary>Abre su canal de MiTubo con uno de los nombres de <see cref="MiTuboStudioRules.NameKeys"/>.</summary>
        public MiTuboStudioRules.Refusal OpenMiTuboChannel(string nameKey) => MiTuboStudioRules.Open(World, Content, World.Player, OwnsCreatorPack, nameKey);

        /// <summary>Graba y publica un video en su canal de MiTubo.</summary>
        public MiTuboPublishResult PublishMiTubo(MiTuboDraft draft) => MiTuboStudioRules.Publish(World, Content, World.Player, OwnsCreatorPack, draft);

        /// <summary>Abre uno de sus videos de MiTubo: sus avisos quedan vistos (-1: todos, al abrir su canal).</summary>
        public void SeeOwnMiTuboVideo(int index) => MiTuboAfterRules.MarkSeen(World.Player, index);

        /// <summary>Corazón (o lo quita) a un comentario de uno de sus videos.</summary>
        public void HeartMiTuboComment(int video, int comment) => MiTuboAfterRules.Heart(World, World.Player, video, comment);

        /// <summary>Fija (o suelta) un comentario de uno de sus videos.</summary>
        public void PinMiTuboComment(int video, int comment) => MiTuboAfterRules.Pin(World.Player, video, comment);

        /// <summary>Responde un comentario de uno de sus videos de una de las formas de <see cref="MiTuboAfterRules.Tones"/>.</summary>
        public void ReplyMiTuboComment(int video, int comment, string tone) => MiTuboAfterRules.Reply(World, Content, World.Player, video, comment, tone);

        /// <summary>Borra un comentario de uno de sus videos.</summary>
        public void DeleteMiTuboComment(int video, int comment) => MiTuboAfterRules.Delete(World, World.Player, video, comment);

        /// <summary>Bloquea a quien escribió ese comentario (un desconocido).</summary>
        public void BlockMiTuboComment(int video, int comment) => MiTuboAfterRules.Block(World.Player, video, comment);

        /// <summary>Manda uno de sus videos por Mensajito a esa persona.</summary>
        public void ShareOwnMiTubo(int video, int toId) => MiTuboAfterRules.Share(World, Content, World.Player, video, toId);

        /// <summary>Le cambia la miniatura a uno de sus videos (una vez).</summary>
        public void ChangeMiTuboThumbnail(int video, int thumbnail, bool bigText) => MiTuboAfterRules.ChangeThumbnail(World, World.Player, video, thumbnail, bigText);

        /// <summary>Empieza un directo en su canal de MiTubo.</summary>
        public MiTuboLiveRules.Refusal StartMiTuboLive(MiTuboLiveDraft draft) => MiTuboLiveRules.Start(World, Content, World.Player, OwnsCreatorPack, draft);

        /// <summary>Pasa un rato del directo (llega una línea al chat).</summary>
        public void NextMiTuboLive() => MiTuboLiveRules.Next(World, Content, World.Player);

        /// <summary>Resuelve lo que pasó en el directo (una de <see cref="MiTuboLiveRules.Answers"/>).</summary>
        public void AnswerMiTuboLive(string answer) => MiTuboLiveRules.Answer(World, World.Player, answer);

        /// <summary>Encuesta, gracias o pedir que se suscriban (una de <see cref="MiTuboLiveRules.Actions"/>).</summary>
        public void ActMiTuboLive(string action) => MiTuboLiveRules.Act(World, Content, World.Player, action);

        /// <summary>Termina el directo y deja su resumen.</summary>
        public void FinishMiTuboLive() => MiTuboLiveRules.Finish(World, World.Player);

        /// <summary>Cierra el resumen del directo; con true, lo guarda como video.</summary>
        public void CloseMiTuboLive(bool save) => MiTuboLiveRules.Close(World, Content, World.Player, save);

        /// <summary>Compra el micrófono para su canal.</summary>
        public void BuyMiTuboMicrophone() => MiTuboLiveRules.BuyMicrophone(World, Content, World.Player);

        /// <summary>El jugador abre un video de MiTubo (cuenta lo que ve este mes).</summary>
        public void WatchMiTubo(string videoKey) => MiTuboRules.Watch(World, Content, World.Player, videoKey);

        /// <summary>El jugador abre MiTubo: los videos nuevos de su gente ya no son avisos.</summary>
        public void OpenMiTubo() => MiTuboRules.Open(World, World.Player);

        /// <summary>Me gusta (o lo quita) a un video de MiTubo.</summary>
        public void LikeMiTubo(string videoKey) => MiTuboRules.ToggleLike(World, Content, World.Player, videoKey);

        /// <summary>Se suscribe (o se desuscribe) de un canal de MiTubo.</summary>
        public void SubscribeMiTubo(string channelKey) => MiTuboRules.ToggleSubscribe(World, Content, World.Player, channelKey);

        /// <summary>Comparte un video de MiTubo por Mensajito con esa persona.</summary>
        public void ShareMiTubo(string videoKey, int toId) => MiTuboRules.Share(World, Content, World.Player, videoKey, toId);

        /// <summary>Apoya con plata el video de alguien de su gente (con el monto número <paramref name="amountIndex"/>).</summary>
        public MiTuboRules.Refusal SupportMiTubo(string videoKey, int amountIndex) => MiTuboRules.Support(World, Content, World.Player, videoKey, amountIndex);

        /// <summary>Comenta un video de MiTubo de una de las formas de <see cref="MiTuboRules.Tones"/>.</summary>
        public string CommentMiTubo(string videoKey, string tone) => MiTuboRules.Comment(World, Content, World.Player, videoKey, tone);

        /// <summary>El jugador vio el aviso de que su canal viene con el paquete Creador de contenido.</summary>
        public void SeeMiTuboLock() => MiTuboRules.SeeLock(World.Player);

        /// <summary>El jugador decide no subir esa foto a Instante.</summary>
        public void SkipInstant(int offerIndex) => InstanteSystem.Skip(World.Player, offerIndex);

        /// <summary>El jugador archiva una de sus fotos de Instante: ya no la ve nadie más.</summary>
        public void ArchiveInstant(int postIndex) => InstanteSystem.Archive(World.Player, postIndex);

        /// <summary>El jugador cambia quién ve una de sus fotos de Instante.</summary>
        public void SetInstantPublic(int postIndex, bool isPublic) => InstanteSystem.SetPublic(World.Player, postIndex, isPublic);

        /// <summary>El jugador vio sus avisos de Instante.</summary>
        public void SeeInstantLikes() => InstanteSystem.SeeLikes(World.Player);

        /// <summary>
        /// El jugador le da me gusta a un perfil de Flechazo de esta semana. Devuelve true si hubo
        /// match (y nació esa persona). No cambia el momento en pantalla: se puede con el tiempo parado.
        /// </summary>
        public bool LikeFlechazo(int profileIndex) => FlechazoRules.Like(World, Content, World.Player, profileIndex) != null;

        /// <summary>El jugador le dice que no a un perfil de Flechazo.</summary>
        public void PassFlechazo(int profileIndex) => FlechazoRules.Pass(World.Player, profileIndex);

        /// <summary>El jugador le escribe primero a un match de Flechazo.</summary>
        public void WriteFlechazo(int matchIndex) => FlechazoRules.Write(World, Content, World.Player, matchIndex);

        /// <summary>El jugador contesta la pregunta de un match de Flechazo.</summary>
        public void ReplyFlechazo(int matchIndex, int replyIndex) => FlechazoRules.Reply(World, Content, World.Player, matchIndex, replyIndex);

        /// <summary>El jugador invita a un match de Flechazo a una cita (lugar número <paramref name="placeIndex"/> de FlechazoRules.DatePlaces).</summary>
        public void InviteFlechazo(int matchIndex, int placeIndex) => FlechazoRules.Invite(World, World.Player, matchIndex, placeIndex);

        /// <summary>El jugador vio un match de Flechazo.</summary>
        public void SeeFlechazo(int matchIndex) => FlechazoRules.See(World.Player, matchIndex);

        /// <summary>El jugador cambia a quién quiere ver y qué edades en Flechazo.</summary>
        public void SetFlechazoSearch(FlechazoShow show, int minAge, int maxAge)
        {
            FlechazoRules.SetShow(World.Player, show);
            FlechazoRules.SetAges(World.Player, minAge, maxAge);
        }

        /// <summary>
        /// El jugador le escribe primero a esa persona por Mensajito (un id de packs/*/escribir/
        /// que se le pueda escribir ahora). Contesta al tiro, según lo que sienta, o lo deja en visto.
        /// </summary>
        public void WriteChat(int otherId, string openerId)
        {
            if (Pending != null)
            {
                throw new InvalidOperationException("Hay un evento pendiente: primero se elige su opción.");
            }

            ChatSystem.Write(World, Content, World.Player, otherId, openerId);
        }

        /// <summary>
        /// Si el tiempo se detiene para que el jugador arme su horario al empezar cada
        /// etapa. Lo encienden las pantallas (consola, Unity); apagado, la vida sigue
        /// con el horario sugerido (simulador y pruebas).
        /// </summary>
        public bool AsksForRoutine
        {
            get => _routine.StopsForNewRoutine;
            set => _routine.StopsForNewRoutine = value;
        }

        /// <summary>
        /// El jugador pone una actividad (por su id) en un bloque de su horario, o lo deja
        /// libre con null. Solo vale lo que <see cref="RoutineRules.Options"/> permite hoy.
        /// </summary>
        public void SetRoutine(int day, RoutineBlock block, string? activityId)
        {
            Routine routine = World.Player.Routine ?? throw new InvalidOperationException("Todavía no hay horario (empieza a los 6 años).");
            if (activityId != null && !RoutineRules.Options(World, Content, World.Player, block).Any(a => a.Id == activityId))
            {
                throw new InvalidOperationException($"'{activityId}' no se puede poner ahí ahora.");
            }

            routine.Set(day, block, activityId);
        }

        /// <summary>El jugador deja su horario como está; la vida sigue con él hasta que lo cambie.</summary>
        public void ConfirmRoutine()
        {
            Routine routine = World.Player.Routine ?? throw new InvalidOperationException("Todavía no hay horario (empieza a los 6 años).");
            routine.Confirmed = true;
        }

        /// <summary>Entradas nuevas del diario del jugador desde la última vez que se pidieron.</summary>
        public IReadOnlyList<JournalEntry> TakeNewJournalEntries()
        {
            var entries = World.Journal.Skip(_journalRead).Where(e => e.CharacterId == World.PlayerId).ToList();
            _journalRead = World.Journal.Count;
            return entries;
        }

        /// <summary>
        /// Texto para el jugador en el idioma dado, con la forma de decirlo del país
        /// donde vive (por ejemplo "es" en Chile usa "es-CL").
        /// </summary>
        public string Text(string key, string language = ContentDatabase.BaseLanguage) =>
            Content.Text(key, Content.LanguageFor(World.Player.Residence?.CountryId, language));
    }
}
