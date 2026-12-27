using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Analysis
{
    /// <summary>
    /// Simula muchas vidas automáticas, decidiendo según la tendencia de cada opción
    /// (personalidad, hogar, historia), y junta
    /// estadísticas. Es reproducible: la misma semilla inicial da el mismo informe.
    /// </summary>
    public sealed class LifeSimulator
    {
        private readonly ContentDatabase _content;

        public LifeSimulator(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        /// <summary>Reglas de semillas a usar (para probar ajustes de equilibrio).</summary>
        public SeedRules SeedRules { get; set; } = new SeedRules();

        /// <summary>Reglas de eventos a usar.</summary>
        public EventRules EventRules { get; set; } = new EventRules();

        /// <summary>
        /// Marca con que los paquetes dicen que alguien busca trabajo. Solo sirve
        /// para contar el desempleo en el informe.
        /// </summary>
        public string JobSearchFlag { get; set; } = "buscando_trabajo";

        /// <summary>Marca que pone el contenido al llegar a la cima de una carrera.</summary>
        public string TopFlag { get; set; } = "llego_a_la_cima";

        /// <summary>
        /// Cuántas vidas se juegan a la vez (una por procesador, si no se dice). Con 1 se juegan
        /// de a una; el informe sale igual con cualquier número.
        /// </summary>
        public int Parallelism { get; set; } = Environment.ProcessorCount;

        /// <summary>Edad hasta la que se mide la densidad de cotización (meses cotizados desde los 18).</summary>
        public const int ContributionDensityAge = 65;

        public SimulationReport Run(int lives, int finalAge, ulong firstSeed = 1) => Run(lives, finalAge, null, firstSeed);

        /// <summary>Simula vidas que nacen en un país elegido (null: al azar, como en el juego).</summary>
        public SimulationReport Run(int lives, int finalAge, string? countryId, ulong firstSeed = 1)
        {
            if (lives <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lives));
            }

            var report = new SimulationReport { Lives = lives, FinalAge = finalAge };
            long totalEvents = 0;
            double health = 0, happiness = 0, smarts = 0, inflation = 0;
            int inflationLives = 0;
            double density = 0;
            int densityLives = 0;
            double womenDensity = 0, menDensity = 0;
            int womenDensityLives = 0, menDensityLives = 0;
            int totalFriends = 0;
            int promotions = 0;
            double motherAffection = 0;
            int mothers = 0;
            double partnerResentment = 0;
            int partners = 0;
            var realSalaries = new List<double>();
            var realMoney = new List<double>();
            var realPensions = new List<double>();
            var realDebts = new List<double>();
            long searchWeeks = 0, searchInterviews = 0;
            var stops = new double[SimulationReport.PaceStages.Length];
            var stageYears = new double[SimulationReport.PaceStages.Length];
            var cards = new double[SimulationReport.PaceStages.Length];
            var asked = new double[SimulationReport.PaceStages.Length];

            // Las vidas se juegan de a varias a la vez (una por procesador): cada una tiene su
            // propia semilla y no comparte nada que cambie, así que da lo mismo que de a una.
            // Lo que se cuenta se suma después, en orden de semilla, para que el informe salga
            // exactamente igual (las sumas con decimales dependen del orden).
            int parallelism = Math.Max(1, Parallelism);
            int batch = parallelism * 4;
            var options = new ParallelOptions { MaxDegreeOfParallelism = parallelism };
            var runs = new LifeRun[Math.Min(batch, lives)];
            for (int i = 0; i < lives; i++)
            {
                int inBatch = i % batch;
                if (inBatch == 0)
                {
                    int first = i;
                    int count = Math.Min(batch, lives - i);
                    Parallel.For(0, count, options, k => runs[k] = Live(firstSeed + (ulong)(first + k), finalAge, countryId));
                }

                LifeRun run = runs[inBatch];
                runs[inBatch] = null!;
                LifeSession session = run.Session;
                for (int st = 0; st < stops.Length; st++)
                {
                    stops[st] += run.Stops[st];
                    cards[st] += run.Cards[st];
                    asked[st] += run.Asked[st];
                }

                report.JobSearchHires += run.JobSearchHires;
                report.WorkByAge.Add(run.WorkByAge);
                searchWeeks += run.SearchWeeks;
                searchInterviews += run.SearchInterviews;

                var player = session.World.Player;
                double yearsLived = (double)player.AgeInWeeks(session.World.Date) / GameDate.WeeksPerYear;
                for (int st = 0; st < stageYears.Length; st++)
                {
                    stageYears[st] += Math.Max(0, Math.Min(yearsLived, SimulationReport.PaceStages[st].To) - SimulationReport.PaceStages[st].From);
                }

                if (!player.IsAlive)
                {
                    report.Deaths++;
                }

                foreach (KeyValuePair<string, bool> seal in SealRules.Achieved(session.World))
                {
                    if (seal.Value)
                    {
                        report.SealCount[seal.Key] = (report.SealCount.TryGetValue(seal.Key, out int had) ? had : 0) + 1;
                    }
                }

                var economy = player.Residence == null ? null : session.World.EconomyOf(player.Residence.CountryId);
                if (economy != null)
                {
                    double years = (double)player.AgeInWeeks(session.World.Date) / GameDate.WeeksPerYear;
                    if (years > 0)
                    {
                        double initialIndex = _content.GetCountry(economy.CountryId).Economy?.Inflation.InitialIndex ?? 1;
                        inflation += Math.Pow(economy.PriceIndex / initialIndex, 1 / years) - 1;
                        inflationLives++;
                    }

                    // Al morir, el dinero y las deudas pasan a la herencia: se miden solo en vidas que siguen.
                    if (player.IsAlive)
                    {
                        realMoney.Add((double)player.Money / economy.PriceIndex);
                    }

                    if (player.Debts.Count > 0)
                    {
                        report.WithDebt++;
                        realDebts.Add((double)player.Debts.Sum(d => d.Balance) / economy.PriceIndex);
                    }

                    if (player.IsAlive && player.Delinquent)
                    {
                        report.Delinquent++;
                    }

                    if (player.Phone != null)
                    {
                        report.WithPhone++;
                    }

                    if (player.Mail != null)
                    {
                        report.WithMail++;
                        report.MailsReceived += player.Mail.Messages.Count;
                    }

                    if (player.Chats != null)
                    {
                        report.WithChats++;
                        report.ChatMessages += player.Chats.Chats.Sum(c => c.Messages.Count(m => !m.FromPlayer));
                        report.ChatPeople += player.Chats.Chats.Count;
                    }

                    if (session.World.Journal.Any(j => j.CharacterId == player.Id && j.TextKey == "diario.correo.estafa"))
                    {
                        report.ScamVictims++;
                    }

                    if (player.IsAlive && player.Pension.HasValue)
                    {
                        report.Retired++;
                        realPensions.Add((double)player.LastPensionPayment / economy.PriceIndex);
                    }

                    if (player.IsAlive && player.Job != null)
                    {
                        realSalaries.Add((double)player.Job.Salary / economy.PriceIndex);
                    }
                }

                if (player.Job?.Position != null)
                {
                    string positionId = player.Job.Position.PositionId;
                    report.FinalPositions[positionId] = report.FinalPositions.TryGetValue(positionId, out int count) ? count + 1 : 1;
                    promotions += _content.GetCareerPosition(positionId).Depth;
                }

                Company? company = session.World.CompanyById(player.Job?.CompanyId);
                if (company != null)
                {
                    report.FinalCompanySizes[company.SizeId] = report.FinalCompanySizes.TryGetValue(company.SizeId, out int sized) ? sized + 1 : 1;
                }

                report.CompaniesClosed += session.World.Companies.Count(c => !c.IsOpen);

                if (player.HasFlag(TopFlag))
                {
                    report.ReachedTop++;
                }

                if (player.IsAlive && player.Studies != null)
                {
                    report.Studying++;
                }

                if (player.IsAlive && player.Job != null)
                {
                    report.Working++;
                    if (player.Job.Kind == JobKind.Informal)
                    {
                        report.WorkingInformal++;
                    }
                }
                else if (player.IsAlive && player.HasFlag(JobSearchFlag))
                {
                    report.Unemployed++;
                }

                if (player.AgeInYears(session.World.Date) >= ContributionDensityAge)
                {
                    const int months = (ContributionDensityAge - 18) * 12;
                    double lifeDensity = Math.Min(1.0, (double)player.ContributedMonths / months);
                    density += lifeDensity;
                    densityLives++;
                    if (player.Sex == Sex.Female)
                    {
                        womenDensity += lifeDensity;
                        womenDensityLives++;
                    }
                    else
                    {
                        menDensity += lifeDensity;
                        menDensityLives++;
                    }
                }

                if (player.IsAlive && player.Money < 0)
                {
                    report.InRed++;
                }

                if (player.IsAlive)
                {
                    int friends = RelationshipRules.WithBond(session.World, player, RelationshipBond.Friend).Count;
                    totalFriends += friends;
                    report.WithFriends += friends > 0 ? 1 : 0;
                    report.WithRival += RelationshipRules.WithBond(session.World, player, RelationshipBond.Rival).Count > 0 ? 1 : 0;
                    if (player.MotherId.HasValue && session.World.TryGetCharacter(player.MotherId.Value, out Character? mother) && mother.IsAlive)
                    {
                        motherAffection += RelationshipRules.Feelings(session.World, mother, player).Affection;
                        mothers++;
                    }

                    if (player.PartnerId.HasValue && session.World.TryGetCharacter(player.PartnerId.Value, out Character? partner))
                    {
                        partnerResentment += RelationshipRules.Feelings(session.World, partner, player).Resentment;
                        partners++;
                    }
                }

                report.WithEx += player.Relationships.Any(r => r.Bond == RelationshipBond.Ex) ? 1 : 0;

                health += player.Stats.Health;
                happiness += player.Stats.Happiness;
                smarts += player.Stats.Smarts;

                foreach (var news in session.World.News)
                {
                    report.NewsCount[news.NewsId] = report.NewsCount.TryGetValue(news.NewsId, out int k) ? k + 1 : 1;
                }

                foreach (var courtCase in session.World.CourtCases.Where(c => c.OwnerId == player.Id))
                {
                    string key = courtCase.TypeId + " → " + (courtCase.Outcome ?? "abierta");
                    report.CourtCaseCount[key] = report.CourtCaseCount.TryGetValue(key, out int c) ? c + 1 : 1;
                }

                report.UnitedAtEnd += player.UnionTypeId != null ? 1 : 0;

                var lived = session.World.EventHistory.Where(r => r.CharacterId == player.Id).ToList();
                totalEvents += lived.Count;
                foreach (KeyValuePair<string, int> repeat in RepetitionRules.RepeatsWithoutReason(lived, _content))
                {
                    report.RepeatsWithoutReason[repeat.Key] = report.RepeatsWithoutReason.TryGetValue(repeat.Key, out int r) ? r + repeat.Value : repeat.Value;
                    report.LivesWithRepeats[repeat.Key] = report.LivesWithRepeats.TryGetValue(repeat.Key, out int l) ? l + 1 : 1;
                }

                foreach (var group in lived.GroupBy(r => r.EventId))
                {
                    report.LivesWithEvent[group.Key] = report.LivesWithEvent.TryGetValue(group.Key, out int n) ? n + 1 : 1;
                    report.EventCount[group.Key] = report.EventCount.TryGetValue(group.Key, out int c) ? c + group.Count() : group.Count();
                }

                foreach (string degree in player.Degrees)
                {
                    report.Degrees[degree] = report.Degrees.TryGetValue(degree, out int d) ? d + 1 : 1;
                }

                if (player.Studies != null)
                {
                    string level = player.Studies.LevelId;
                    report.StillStudying[level] = report.StillStudying.TryGetValue(level, out int st) ? st + 1 : 1;
                }

                foreach (string flag in player.Flags)
                {
                    report.FinalFlags[flag] = report.FinalFlags.TryGetValue(flag, out int f) ? f + 1 : 1;
                }

                foreach (Seed s in session.World.Seeds.All)
                {
                    if (!report.Seeds.TryGetValue(s.TypeId, out SeedStats? stats))
                    {
                        stats = new SeedStats();
                        report.Seeds.Add(s.TypeId, stats);
                    }

                    stats.Planted++;
                    if (s.AwakenedDate.HasValue)
                    {
                        stats.Awakened++;
                    }

                    switch (s.State)
                    {
                        case SeedState.Resolved:
                            stats.Resolved++;
                            break;
                        case SeedState.Expired:
                            stats.Expired++;
                            break;
                        default:
                            stats.Open++;
                            break;
                    }
                }
            }

            report.AverageHealth = health / lives;
            report.AverageHappiness = happiness / lives;
            report.AverageSmarts = smarts / lives;
            report.AverageEventsPerLife = (double)totalEvents / lives;
            for (int st = 0; st < stops.Length; st++)
            {
                report.StopsPerYear[st] = stageYears[st] > 0 ? stops[st] / stageYears[st] : (double?)null;
                report.CardsPerYear[st] = stageYears[st] > 0 ? cards[st] / stageYears[st] : (double?)null;
                report.AskedPerYear[st] = stageYears[st] > 0 ? asked[st] / stageYears[st] : (double?)null;
            }
            report.AverageAnnualInflation = inflationLives == 0 ? 0 : inflation / inflationLives;
            report.AverageContributionDensity = densityLives == 0 ? 0 : density / densityLives;
            report.WomenContributionDensity = womenDensityLives == 0 ? 0 : womenDensity / womenDensityLives;
            report.MenContributionDensity = menDensityLives == 0 ? 0 : menDensity / menDensityLives;
            report.AverageFriends = lives == 0 ? 0 : (double)totalFriends / lives;
            report.AverageSearchWeeks = report.JobSearchHires == 0 ? 0 : (double)searchWeeks / report.JobSearchHires;
            report.AverageInterviewsPerHire = report.JobSearchHires == 0 ? 0 : (double)searchInterviews / report.JobSearchHires;
            int inCareer = report.FinalPositions.Values.Sum();
            report.AveragePromotions = inCareer == 0 ? 0 : (double)promotions / inCareer;
            report.AverageMotherAffection = mothers == 0 ? 0 : motherAffection / mothers;
            report.AveragePartnerResentment = partners == 0 ? 0 : partnerResentment / partners;
            realSalaries.Sort();
            report.MedianRealSalary = realSalaries.Count == 0 ? 0 : realSalaries[realSalaries.Count / 2];
            realDebts.Sort();
            report.MedianRealDebt = realDebts.Count == 0 ? 0 : realDebts[realDebts.Count / 2];
            realPensions.Sort();
            report.MedianRealPension = realPensions.Count == 0 ? 0 : realPensions[realPensions.Count / 2];
            realMoney.Sort();
            report.MedianRealMoney = realMoney.Count == 0 ? 0 : realMoney[realMoney.Count / 2];
            report.NeverSeenEvents.AddRange(_content.Events.Select(e => e.Id).Where(id => !report.LivesWithEvent.ContainsKey(id)));
            return report;
        }

        /// <summary>Lo que deja una vida jugada: la partida al final y lo que se contó mientras se jugaba.</summary>
        private sealed class LifeRun
        {
            public LifeRun(LifeSession session)
            {
                Session = session;
            }

            public LifeSession Session { get; }

            /// <summary>Cuántas veces se detuvo el tiempo en cada etapa (<see cref="SimulationReport.PaceStages"/>).</summary>
            public double[] Stops { get; } = new double[SimulationReport.PaceStages.Length];

            /// <summary>Cuántas decisiones chicas llegaron en carta, por etapa de edad.</summary>
            public double[] Cards { get; } = new double[SimulationReport.PaceStages.Length];

            /// <summary>Cuántos momentos pidió o agendó el jugador, por etapa de edad (no cuentan como parada).</summary>
            public double[] Asked { get; } = new double[SimulationReport.PaceStages.Length];

            public int JobSearchHires { get; set; }

            /// <summary>Trabajo en cada cumpleaños de esta vida.</summary>
            public WorkByAge WorkByAge { get; } = new WorkByAge();

            public long SearchWeeks { get; set; }

            public long SearchInterviews { get; set; }
        }

        /// <summary>Juega una vida automática hasta <paramref name="finalAge"/> o hasta que muere.</summary>
        private LifeRun Live(ulong seed, int finalAge, string? countryId)
        {
            var session = new LifeSession(_content, seed, countryId, SeedRules, EventRules);
            session.TimeMachine.Enabled = false; // sin fotos del mundo, para ir rápido
            var run = new LifeRun(session);
            var chooser = new GameRandom(seed).Fork("simulador.decisiones");
            var decider = new AutoDecider(_content);
            var texter = new GameRandom(seed).Fork("simulador.mensajito");
            var initiative = new GameRandom(seed).Fork("simulador.iniciativa");
            var doctorVisits = new GameRandom(seed).Fork("simulador.salud");
            var homeVisits = new GameRandom(seed).Fork("simulador.casa");
            int target = finalAge * GameDate.WeeksPerYear;
            int lastBirthday = -1;

            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                PendingEvent? pending = session.Pending;
                if (pending != null)
                {
                    // Lo que pidió o agendó el jugador (revisar un gasto, pedir vacaciones, su hora
                    // médica, ir a ver una casa) no lo interrumpe: lo empezó él. Se cuenta aparte.
                    EventDefinition asked = _content.GetEvent(pending.EventId);
                    if (asked.OnRequest != null || asked.OnPlayerDate || asked.FollowsAnother)
                    {
                        run.Asked[PaceStage(session.PlayerAgeInYears)]++;
                    }
                    else
                    {
                        run.Stops[PaceStage(session.PlayerAgeInYears)]++;
                    }

                    JobSearch? search = session.World.Player.JobSearch;
                    int weeks = search?.Weeks ?? 0, interviews = search?.Interviews ?? 0;
                    session.Choose(decider.Choose(session.World, pending, chooser));
                    if (search != null && session.World.Player.JobSearch == null && session.World.Player.Job != null)
                    {
                        // Encontró trabajo buscándolo: cuánto demoró y a cuántas entrevistas fue.
                        run.JobSearchHires++;
                        run.SearchWeeks += weeks;
                        run.SearchInterviews += interviews;
                    }

                    continue;
                }

                // Las cartas del mes (decisiones chicas, D15-7): una parada para todas.
                if (session.Cards.Count > 0)
                {
                    run.Stops[PaceStage(session.PlayerAgeInYears)]++;
                    run.Cards[PaceStage(session.PlayerAgeInYears)] += session.Cards.Count;
                    while (session.Cards.Count > 0)
                    {
                        session.ChooseCard(0, decider.Choose(session.World, session.Cards[0], chooser));
                    }
                }

                lastBirthday = RecordBirthdays(session, run, lastBirthday);

                // Como quien juega mira el celular seguido: avanza de a un mes, baja lo que su vida le pide
                // en Vitrina (banco, portal, casas, Mercado) y contesta sus mensajes.
                DownloadAppsFromLife(session);
                AnswerChats(session, texter);
                if (TakeInitiative(session, initiative))
                {
                    continue;
                }

                BookDoctor(session, doctorVisits);
                VisitHome(session, homeVisits);

                session.Advance(Math.Min(ChatCheckWeeks, target - session.World.Player.AgeInWeeks(session.World.Date)));
            }

            return run;
        }

        /// <summary>
        /// Anota el trabajo en cada cumpleaños que pasó desde la última vez (la vida avanza de a
        /// un mes, así que cada cumpleaños se anota con cómo estaba la persona ese mes).
        /// </summary>
        private int RecordBirthdays(LifeSession session, LifeRun run, int lastBirthday)
        {
            var player = session.World.Player;
            int age = player.AgeInYears(session.World.Date);
            for (int birthday = lastBirthday + 1; birthday <= age; birthday++)
            {
                bool working = player.Job != null;
                run.WorkByAge.Record(birthday, working, working && player.Job!.Kind == JobKind.Informal, player.HasFlag(JobSearchFlag), player.Sex == Sex.Female);
            }

            return Math.Max(lastBirthday, age);
        }

        /// <summary>Quien juega contesta la mayoría de sus mensajes de Mensajito (3 de cada 4), con cualquier respuesta; el resto los deja en visto.</summary>
        private static int PaceStage(int age)
        {
            for (int i = 0; i < SimulationReport.PaceStages.Length; i++)
            {
                if (age < SimulationReport.PaceStages[i].To)
                {
                    return i;
                }
            }

            return SimulationReport.PaceStages.Length - 1;
        }

        public const double ChatAnswerChance = 0.75;

        /// <summary>Cada cuántas semanas, como mucho, la vida simulada mira Mensajito.</summary>
        public const int ChatCheckWeeks = 4;

        /// <summary>
        /// Lo que quien juega pide por su cuenta (los botones "a_pedido": pedir un aumento,
        /// tomar vacaciones, renunciar): cada mes, cada uno con la probabilidad de su
        /// "por_ano" / 12 para esa personalidad. Devuelve si pidió algo (queda pendiente).
        /// </summary>
        private static bool TakeInitiative(LifeSession session, GameRandom chooser)
        {
            foreach (Content.EventDefinition ev in session.Requestable())
            {
                var scope = new Events.EventScope(session.World, session.Content, session.World.Player, null, readOnly: true);
                double perMonth = Math.Max(0, ev.OnRequest!.PerYearFor(scope)) / 12;
                if (chooser.Chance(Math.Min(1, perMonth)) && session.Request(ev.Id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cuántas horas médicas pide al año quien juega, en promedio (supuesto del simulador, no un dato del juego).</summary>
        public const double DoctorVisitsPerYear = 1;

        /// <summary>
        /// Quien juega pide hora al médico de vez en cuando (D8-1b): en el Cesfam si su previsión lo deja
        /// y si no en la consulta particular, y vuelve con quien ya lo atendió (así llega a tener médico de cabecera).
        /// </summary>
        private static void BookDoctor(LifeSession session, GameRandom chooser)
        {
            Character player = session.World.Player;
            if (player.Appointment != null || player.AgeInYears(session.World.Date) < Health.HealthPlaceRules.MinAge
                || !chooser.Chance(DoctorVisitsPerYear * ChatCheckWeeks / GameDate.WeeksPerYear)
                || Life.FreeTimeRules.Left(session.World, session.Content, player) < 1)
            {
                return;
            }

            Content.HealthPlaceDefinition? place = Health.HealthPlaceRules.Places(session.Content, player)
                .FirstOrDefault(p => Health.HealthPlaceRules.CanUse(session.Content, player, p));
            if (place == null)
            {
                return;
            }

            IReadOnlyList<Character> doctors = session.EnterHealthPlace(place.Id);
            Character doctor = doctors.OrderByDescending(d => Health.HealthPlaceRules.VisitsWith(player, d.Id)).First();
            if (Health.HealthPlaceRules.VisitsWith(player, doctor.Id) == 0)
            {
                doctor = doctors[chooser.NextInt(doctors.Count)];
            }

            session.BookAppointment(place.Id, doctor.Id);
        }

        /// <summary>Cuántas casas en venta va a ver al año quien juega entre los 25 y los 55, en promedio (supuesto del simulador, no un dato del juego).</summary>
        public const double HomeVisitsPerYear = 0.2;

        /// <summary>
        /// Quien juega va a ver de vez en cuando una casa en venta de la app de casas (D7b-1b): un
        /// aviso al azar de su comuna o de la primera con avisos, si no está viendo otra.
        /// </summary>
        private static void VisitHome(LifeSession session, GameRandom chooser)
        {
            Character player = session.World.Player;

            // Si ya eligió una casa, decide cómo pagarla (D7b-1c): al contado si le alcanza; si no,
            // pide la preaprobación con el pie mínimo y el plazo del aviso (antes, si le falta pie, le pide
            // ayuda a su familia). Si todos dicen que no, la deja.
            if (Economy.MortgageRules.CanDecide(player) && player.HomePurchase!.Requests.All(r => r.Result != null))
            {
                Content.PurchaseTermsDefinition terms = Economy.PurchaseRules.Terms(session.Content, player)!;
                if (Economy.MortgageRules.CanPayCash(session.World, session.Content, player))
                {
                    session.PayHomeCash();
                }
                else if (player.HomePurchase.Requests.Count == 0)
                {
                    // Si no le alcanza el pie, primero le pide a su familia la parte más chica (D7b-1c2) y espera que contesten.
                    decimal shortfall = Economy.DownPaymentHelpRules.Shortfall(session.World, session.Content, player, terms.MinDownPayment, terms.ListingTermYears);
                    var askable = Economy.DownPaymentHelpRules.Relatives(session.World, session.Content, player)
                        .Where(r => Economy.DownPaymentHelpRules.RequestTo(player, r.Value.Id) == null
                            && Economy.DownPaymentHelpRules.CanAsk(session.World, session.Content, player, r.Value.Id, shortfall))
                        .ToList();
                    if (askable.Count > 0)
                    {
                        foreach (KeyValuePair<string, Character> relative in askable)
                        {
                            session.AskFamilyForDownPayment(relative.Value.Id, Economy.DownPaymentHelpRules.Definition(session.Content, player)!.Shares.Min(), terms.MinDownPayment, terms.ListingTermYears);
                        }
                    }
                    else if (player.HomePurchase.FamilyHelp.All(h => h.Amount != null))
                    {
                        session.RequestMortgage(terms.MinDownPayment, terms.ListingTermYears);
                    }
                }
                else if (Economy.MortgageRules.ApprovedBanks(session.Content, player).Count == 0)
                {
                    session.KeepLookingForHome();
                }
                else
                {
                    session.AcceptMortgage(Economy.MortgageRules.ApprovedBanks(session.Content, player)[0].BankId);
                }

                return;
            }

            int age = player.AgeInYears(session.World.Date);
            if (age < 25 || age > 55 || !Economy.HomeVisitRules.CanSchedule(session.World, session.Content, player)
                || !chooser.Chance(HomeVisitsPerYear * ChatCheckWeeks / GameDate.WeeksPerYear)
                || Life.FreeTimeRules.Left(session.World, session.Content, player) < 1)
            {
                return;
            }

            IReadOnlyList<Content.CommuneDefinition> communes = Economy.PurchaseRules.Communes(session.Content, player);
            Content.CommuneDefinition? commune = communes.FirstOrDefault(c => c.Id == player.Residence?.CommuneId) ?? communes.FirstOrDefault();
            IReadOnlyList<Economy.SaleListing> listings = commune == null
                ? Array.Empty<Economy.SaleListing>()
                : Economy.PurchaseRules.Listings(session.World, session.Content, player, commune.Id);
            if (listings.Count > 0)
            {
                session.ScheduleHomeVisit(listings[chooser.NextInt(listings.Count)].Id);
            }
        }

        /// <summary>
        /// Baja las apps que su vida le pide (Vitrina, "la vida te avisa y tú la bajas"). Antes de
        /// Vitrina estas aparecían solas; así el simulador juega igual que antes.
        /// </summary>
        private static void DownloadAppsFromLife(LifeSession session)
        {
            foreach (Devices.AppSuggestion suggestion in Devices.AppStoreRules.Suggestions(session.World, session.Content, session.World.Player))
            {
                if (suggestion.FromLife && Devices.AppStoreRules.Supervisor(session.World, session.Content, session.World.Player) == null)
                {
                    session.DownloadApp(suggestion.AppId);
                }
            }
        }

        private static void AnswerChats(LifeSession session, GameRandom chooser)
        {
            Devices.ChatInbox? inbox = session.World.Player.Chats;
            if (inbox == null)
            {
                return;
            }

            foreach (Devices.Chat chat in inbox.Chats.Where(c => c.AwaitingReply != null).ToList())
            {
                Content.ChatDefinition? definition = session.Content.Chat(chat.AwaitingReply!);
                if (definition == null || definition.Replies.Count == 0 || !chooser.Chance(ChatAnswerChance))
                {
                    continue;
                }

                session.ReplyChat(chat.OtherId, chooser.NextInt(definition.Replies.Count));
            }

            // Y de vez en cuando le escribe primero a alguien de su vida.
            if (!chooser.Chance(ChatWriteChance))
            {
                return;
            }

            IReadOnlyList<Character> contacts = Devices.ChatSystem.Contacts(session.World, session.World.Player);
            if (contacts.Count == 0)
            {
                return;
            }

            Character other = chooser.Pick(contacts);
            IReadOnlyList<Content.ChatOpenerDefinition> openers = Devices.ChatSystem.OpenersFor(session.World, session.Content, session.World.Player, other);
            if (openers.Count > 0)
            {
                session.WriteChat(other.Id, chooser.Pick(openers).Id);
            }
        }

        /// <summary>Cada vez que mira el celular, la probabilidad de que le escriba primero a alguien.</summary>
        public const double ChatWriteChance = 0.25;
    }
}
