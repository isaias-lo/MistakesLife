using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Mercado, parte 4c: llegar a gerente general. El cargo lo nombra el directorio (no se
    /// asciende), el puesto se abre cuando el gerente se va, compites contra alguien de afuera con
    /// nombre, te entrevistan en la sala del directorio y, ya arriba, tus acciones tienen candado en
    /// el mes de los resultados.
    /// </summary>
    public class ManagerSuccessionTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        private static GeneralManagerDefinition Rules => Chile.GeneralManager!;

        private const string Hotel = "accion.chile.hotel_cordillera";

        private const string Moment = "evento.chile.bolsa.entrevista_gerencia";

        private const string Finance = "carrera.contabilidad.cargo.gerente_finanzas";

        private const string General = "carrera.contabilidad.cargo.gerente_general";

        /// <summary>
        /// Una vida en Chile a los 40 años que trabaja en el Hotel Cordillera (que está en la bolsa)
        /// como gerente de finanzas, con el tiempo y el desempeño que pide el directorio.
        /// </summary>
        private static LifeSession FinanceManager(int months = 30, int performance = 80)
        {
            var session = new LifeSession(Content, 11, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (40 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            while (session.Pending is PendingEvent old)
            {
                session.Choose(old.AvailableOptions[0]);
            }

            Character player = world.Player;
            if (player.Phone == null)
            {
                PhoneRules.GivePhone(world, Content, player);
            }

            PhoneRules.CreateMail(world, player);
            player.Phone!.Install(ChatSystem.AppId);
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, Content, player, null, readOnly: false));
            player.Phone.Install(StockMarketRules.AppId);
            player.Money = 20000000m;
            Place(world, player, Finance, months, performance);
            return session;
        }

        private static void Place(World world, Character player, string positionId, int months, int performance)
        {
            StockQuote quote = StockMarketRules.Ensure(world, Content, "pais.chile")!.Quote(Hotel)!;
            CareerAreaDefinition area = Content.GetCareer("carrera.contabilidad").Areas[0];
            Job job = CareerLadder.Place(player, JobKind.Employee, 3000000m, world.EconomyOf("pais.chile")!.PriceIndex, area, Content.GetCareerPosition(positionId));
            job.CompanyId = quote.CompanyId;
            job.MonthsInPosition = months;
            job.Performance = performance;
            player.Job = job;
            player.WorkStatus = WorkStatus.Working;
        }

        private static StockQuote HotelQuote(World world) => world.StockMarketOf("pais.chile")!.Quote(Hotel)!;

        /// <summary>El gerente general del hotel deja el cargo y la bolsa mira a sus gerentes esa semana.</summary>
        private static void ManagerLeaves(World world)
        {
            StockQuote quote = HotelQuote(world);
            Character manager = StockMarketRules.ManagerFor(world, Content, world.CompanyById(quote.CompanyId)!)!;
            manager.Job = null;
            StockMarketRules.EnsureManagers(world, Content, world.StockMarketOf("pais.chile")!, Chile);
        }

        /// <summary>Juega hasta que se detiene el tiempo en la sala del directorio; null si no pasó.</summary>
        private static PendingEvent? AdvanceToInterview(LifeSession session)
        {
            for (int i = 0; i < 6; i++)
            {
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == Moment)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }

            return session.Pending is PendingEvent last && last.EventId == Moment ? last : null;
        }

        /// <summary>Juega hasta que el directorio decide.</summary>
        private static void AdvanceToDecision(LifeSession session)
        {
            ManagerSuccession succession = HotelQuote(session.World).Succession!;
            for (int i = 0; i < 8 && succession.IsOpen; i++)
            {
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }

            Assert.True(succession.Decided);
        }

        private static int Option(PendingEvent pending, string textKey) =>
            pending.AvailableOptions.Single(i => Content.GetEvent(pending.EventId).Options[i].TextKey == textKey);

        [Fact]
        public void GerenteGeneral_NoSeAsciende_LoNombraElDirectorioDesdeElCargoMasAlto()
        {
            CareerAreaDefinition area = Content.GetCareer("carrera.contabilidad").Areas[0];
            CareerPositionDefinition general = Content.GetCareerPosition(General);

            Assert.True(general.ByBoard);
            Assert.Same(general, area.BoardPosition);
            Assert.Equal(Finance, general.Previous!.Id);
            Assert.DoesNotContain(general, area.Ladder);
            Assert.DoesNotContain(area.Ladder, p => p.NextPositions.Contains(general));
            Assert.Equal(general.Previous.Depth + 1, general.Depth);

            // Quien fue gerente general y busca otra pega entra al cargo más alto, no a gerente general.
            World world = FinanceManager().World;
            Place(world, world.Player, General, 12, 80);
            world.Player.LastPosition = world.Player.Job!.Position;
            world.Player.Job = null;
            Assert.Equal(Finance, CareerLadder.StartingPosition(Content, world.Player, area).Id);
        }

        [Fact]
        public void SiSeVaElGerente_YEstasEnElCargoMasAlto_ElDirectorioTeLlama_ContraAlguienDeAfuera()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            Character player = world.Player;
            StockQuote quote = HotelQuote(world);

            Assert.True(ManagerSuccessionRules.FromTop(world, Content, player, quote, Rules));
            ManagerLeaves(world);

            ManagerSuccession open = Assert.IsType<ManagerSuccession>(ManagerSuccessionRules.Open(world, player));
            Assert.False(open.ViaContacts);
            Assert.Equal(world.Date.AddWeeks(Rules.InterviewWeeks), open.InterviewDate);
            Character rival = world.Characters.Single(c => c.Id == open.RivalId);
            Assert.NotEqual(quote.CompanyId, rival.Job?.CompanyId);
            Assert.NotNull(quote.ChairId);
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == ManagerSuccessionRules.CalledJournal);

            // Mientras el directorio busca, no llega otro gerente.
            Assert.Null(StockMarketRules.ManagerOf(world, world.CompanyById(quote.CompanyId)!));
        }

        [Fact]
        public void SinElTiempoEnElCargo_ElDirectorioNoTeLlama_YLlegaOtroGerente()
        {
            World world = FinanceManager(months: 6).World;

            ManagerLeaves(world);

            Assert.Null(ManagerSuccessionRules.Open(world, world.Player));
            Assert.NotNull(StockMarketRules.ManagerOf(world, world.CompanyById(HotelQuote(world).CompanyId)!));
        }

        [Fact]
        public void ElGerenteQueSeVa_SeQuedaHastaQueElDirectorioDecide()
        {
            World world = FinanceManager().World;
            StockQuote quote = HotelQuote(world);
            Company company = world.CompanyById(quote.CompanyId)!;
            Character manager = StockMarketRules.ManagerFor(world, Content, company)!;

            Assert.True(ManagerSuccessionRules.TryOpen(world, Content, world.StockMarketOf("pais.chile")!, Chile, quote, company, manager, world.Random.Fork("prueba")));
            StockMarketRules.EnsureManagers(world, Content, world.StockMarketOf("pais.chile")!, Chile);

            Assert.Equal(manager.Id, StockMarketRules.ManagerOf(world, company)!.Id);
            Assert.Equal(manager.Id, quote.Succession!.OutgoingId);
        }

        [Fact]
        public void LaEntrevista_PasaEnLaSalaDelDirectorio_ConQuienLoPreside()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            Character player = world.Player;
            ManagerLeaves(world);
            int chairId = HotelQuote(world).ChairId!.Value;
            var presenter = new LifePresenter(session);

            PendingEvent pending = AdvanceToInterview(session)!;

            Assert.NotNull(pending);
            Assert.Equal(chairId, EventSystem.PersonOf(world, pending)!.Id);
            MomentSceneView scene = presenter.MomentScene()!;
            Assert.Equal(ManagerSuccessionRules.InterviewShape, scene.Outing!.Shape);
            Assert.Contains(Content.Text(Hotel), scene.Caption);

            session.Choose(Option(pending, "opcion.bolsa.gerencia.plan"));

            Assert.Equal(ManagerSuccessionRules.AnswerPlan, HotelQuote(world).Succession!.Answer);
            Assert.NotNull(player.RelationshipWith(chairId));
            Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == "diario.bolsa.gerencia.entrevista");
        }

        [Fact]
        public void ElDirectorioDecide_ConElSueldoDelCargo_OEligeALaOtraPersona()
        {
            LifeSession session = FinanceManager(performance: 95);
            World world = session.World;
            Character player = world.Player;
            ManagerLeaves(world);
            ManagerSuccession succession = HotelQuote(world).Succession!;
            PendingEvent pending = AdvanceToInterview(session)!;
            session.Choose(Option(pending, "opcion.bolsa.gerencia.plan"));

            AdvanceToDecision(session);

            Company company = world.CompanyById(HotelQuote(world).CompanyId)!;
            Character manager = StockMarketRules.ManagerOf(world, company)!;
            if (succession.Won)
            {
                Assert.Equal(player.Id, manager.Id);
                Assert.Equal(General, player.Job!.Position!.PositionId);
                Assert.Equal(Rules.Salary, player.Job.BaseSalary);
                Assert.True(ManagerSuccessionRules.IsGeneralManager(world, player));
                Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == ManagerSuccessionRules.WonJournal);
            }
            else
            {
                Assert.Equal(succession.RivalId, manager.Id);
                Assert.Equal(General, manager.Job!.Position!.PositionId);
                Assert.Contains(world.Journal, e => e.CharacterId == player.Id && e.TextKey == ManagerSuccessionRules.LostJournal);
            }

            Assert.Contains(world.StockMarketOf("pais.chile")!.Events, e => e.InstrumentId == Hotel && e.EventId == StockMarketRules.ManagerEvent);
        }

        [Fact]
        public void SiTeRetiras_ElCargoEsDeLaOtraPersona()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            ManagerLeaves(world);
            ManagerSuccession succession = HotelQuote(world).Succession!;
            PendingEvent pending = AdvanceToInterview(session)!;
            session.Choose(Option(pending, "opcion.bolsa.gerencia.retirarse"));

            AdvanceToDecision(session);

            Assert.False(succession.Won);
            Assert.Equal(succession.RivalId, StockMarketRules.ManagerOf(world, world.CompanyById(HotelQuote(world).CompanyId)!)!.Id);
            Assert.Equal(Finance, world.Player.Job!.Position!.PositionId);
        }

        [Fact]
        public void LaOpcion_SubeConTuDesempeno_ConLaRespuestaQueCalza_YSiElDirectorioTeConoce()
        {
            World world = FinanceManager(performance: 70).World;
            Character player = world.Player;
            ManagerLeaves(world);
            StockQuote quote = HotelQuote(world);
            ManagerSuccession succession = quote.Succession!;

            Assert.Equal(0, ManagerSuccessionRules.WinChance(world, player, quote, succession, Rules));
            succession.Answer = ManagerSuccessionRules.AnswerWithdraw;
            Assert.Equal(0, ManagerSuccessionRules.WinChance(world, player, quote, succession, Rules));

            succession.Answer = ManagerSuccessionRules.AnswerPlan;
            double plain = ManagerSuccessionRules.WinChance(world, player, quote, succession, Rules);
            Assert.Equal(Rules.Internal * ((0.70 + ManagerSuccessionRules.AnswerFit(quote, succession.Answer))), plain, 6);

            Character chair = world.Characters.Single(c => c.Id == quote.ChairId);
            Life.RelationshipRules.Edit(world, chair, player).Trust = Rules.MinTrust;
            Assert.Equal(plain + (Rules.Internal * ManagerSuccessionRules.KnownWeight), ManagerSuccessionRules.WinChance(world, player, quote, succession, Rules), 6);

            player.Job!.Performance = 40;
            Assert.True(ManagerSuccessionRules.WinChance(world, player, quote, succession, Rules) < plain);
        }

        [Fact]
        public void LaRespuestaQueCalza_DependeDeComoLeVaALaEmpresa()
        {
            var quote = new StockQuote(Hotel, 100m);
            Assert.True(ManagerSuccessionRules.AnswerFit(quote, ManagerSuccessionRules.AnswerPlan) > 0);
            Assert.Equal(0, ManagerSuccessionRules.AnswerFit(quote, ManagerSuccessionRules.AnswerResults));
        }

        [Fact]
        public void SinEstarArriba_PeroConociendoAlDirectorio_PuedeLlamarte()
        {
            World world = FinanceManager().World;
            Character player = world.Player;
            Place(world, player, "carrera.contabilidad.cargo.contador_senior", 30, 80);
            StockQuote quote = HotelQuote(world);
            Character chair = StockMeetingRules.ChairFor(world, Content, player, Hotel)!;

            Assert.False(ManagerSuccessionRules.FromTop(world, Content, player, quote, Rules));
            Assert.False(ManagerSuccessionRules.ByContacts(world, Content, player, quote, Rules));

            Life.RelationshipRules.Edit(world, chair, player).Trust = Rules.MinTrust;
            Assert.True(ManagerSuccessionRules.ByContacts(world, Content, player, quote, Rules));
        }

        [Fact]
        public void ComoGerente_NoCompraNiVendeTusAcciones_ElMesDeLosResultados()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            Character player = world.Player;
            Place(world, player, General, 6, 70);
            HotelQuote(world).GeneralManagerId = player.Id;

            for (int i = 0; i < GameDate.WeeksPerYear && !Rules.ResultsMonths.Contains(world.Date.Month); i++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            Place(world, player, General, 6, 70);
            player.Money = 20000000m;
            Assert.Contains(world.Date.Month, Rules.ResultsMonths);
            Assert.Equal(StockMarketRules.Refusal.Blackout, StockMarketRules.Buy(world, Content, player, Hotel, 100));
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, "accion.chile.banco_nacional", 100));
            Assert.False(ManagerSuccessionRules.Blackout(world, Content, player, "accion.chile.banco_nacional"));
        }

        [Fact]
        public void SiEresElGerente_ElAzarNoTeSaca()
        {
            World world = FinanceManager().World;
            Character player = world.Player;
            Place(world, player, General, 6, 70);
            StockQuote quote = HotelQuote(world);
            quote.GeneralManagerId = player.Id;

            for (int week = 0; week < 3 * GameDate.WeeksPerYear; week++)
            {
                StockMarketRules.EnsureManagers(world, Content, world.StockMarketOf("pais.chile")!, Chile);
                world.AdvanceWeek();
            }

            Assert.Equal(player.Id, quote.GeneralManagerId);
            Assert.Equal(General, player.Job!.Position!.PositionId);
        }

        [Fact]
        public void LaBusqueda_SeGuarda_ConLaOtraPersonaYTuRespuesta()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            ManagerLeaves(world);
            ManagerSuccession open = HotelQuote(world).Succession!;
            open.Answer = ManagerSuccessionRules.AnswerCandor;

            World loaded = LifeSession.Load(Content, session.SaveToText()).World;

            ManagerSuccession saved = loaded.StockMarketOf("pais.chile")!.Quote(Hotel)!.Succession!;
            Assert.Equal(open.RivalId, saved.RivalId);
            Assert.Equal(open.InterviewDate, saved.InterviewDate);
            Assert.Equal(open.DecisionDate, saved.DecisionDate);
            Assert.Equal(ManagerSuccessionRules.AnswerCandor, saved.Answer);
            Assert.True(saved.IsOpen);
        }

        [Fact]
        public void EntrevistaGerencia_ConOtraRespuesta_EsUnError()
        {
            World world = FinanceManager().World;
            Assert.Throws<System.ArgumentException>(() => ManagerSuccessionRules.Answer(world, world.Player, "chiste"));
        }

        [Fact]
        public void FichaDeTuEmpresa_MuestraElCaminoAGerenteGeneral_YDespuesLaOtraPersona()
        {
            LifeSession session = FinanceManager();
            var presenter = new LifePresenter(session);

            MercadoCareerView before = presenter.MercadoCard(Hotel)!.Career!;
            Assert.False(before.IsManager);
            Assert.Equal(5, before.Checks.Count);
            Assert.True(before.Checks[0].Done);
            Assert.False(before.Checks[4].Done); // el puesto todavía tiene gerente
            Assert.Null(before.Rival);

            ManagerLeaves(session.World);
            MercadoCareerView open = presenter.MercadoCard(Hotel)!.Career!;
            Assert.NotNull(open.Rival);
            Assert.Equal(4, open.Checks.Count);
            Assert.False(string.IsNullOrEmpty(open.StatusLabel));

            // En otra empresa de la bolsa no aparece tu camino.
            Assert.Null(presenter.MercadoCard("accion.chile.banco_nacional")!.Career);
        }

        [Fact]
        public void SiEresGerenteGeneral_LaFichaLoDice_YMuestraElCandado()
        {
            LifeSession session = FinanceManager();
            World world = session.World;
            Assert.NotNull(ManagerSuccessionRules.WorkAt(world, Content, world.Player, Hotel, General, 12, 80));
            HotelQuote(world).GeneralManagerId = world.Player.Id;

            MercadoCareerView view = new LifePresenter(session).MercadoCard(Hotel)!.Career!;

            Assert.True(view.IsManager);
            Assert.Empty(view.Checks);
            Assert.False(string.IsNullOrEmpty(view.LockLabel));
            Assert.Equal(Rules.ResultsMonths.Contains(world.Date.Month), view.Locked);
        }
    }
}
