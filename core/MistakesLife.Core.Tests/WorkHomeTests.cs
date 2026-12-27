using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Life;
using MistakesLife.Core.Work;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Trabajo en una sola pantalla (D16c, parte 3): tu empresa, la tarea del mes, tu jefa y tu equipo.</summary>
    public class WorkHomeTests
    {
        private const string Development = "carrera.software.area.desarrollo";
        private const string Raise = "evento.pega.pedir_aumento";
        private const string Quit = "evento.pega.renunciar";

        private static LifeSession Working()
        {
            LifeSession session = WorkTaskTests.WorkingIn(Development);
            session.World.Player.Routine ??= new Life.Routine("libre");
            return session;
        }

        /// <summary>Le deja una sola tarea para más adelante, con su plazo en unas semanas.</summary>
        private static string LaterTask(LifeSession session)
        {
            const string id = "tarea.software.bug_produccion";
            Job job = session.World.Player.Job!;
            job.Tasks.Clear();
            job.TasksWeek = session.World.Date.TotalWeeks;
            job.Tasks.Add(new WorkTask(id, session.World.Date.TotalWeeks + 3));
            return id;
        }

        [Fact]
        public void SinPega_NoHayPantallaDeTrabajo()
        {
            var session = new LifeSession(RepoPacks.Content, 3, "pais.chile");

            Assert.Null(new LifePresenter(session).WorkHome());
            Assert.Null(new LifePresenter(session).WorkCompany());
        }

        [Fact]
        public void Resumen_TraeTuEmpresaTuJefaYTuEquipo()
        {
            LifeSession session = Working();
            var presenter = new LifePresenter(session);

            WorkHomeView home = presenter.WorkHome()!;

            Assert.False(string.IsNullOrEmpty(home.Company));
            Assert.Equal(WorkRules.Boss(session.World, session.World.Player)!.Id, home.Team!.Boss!.Id);
            Assert.Equal(presenter.Team()!.Colleagues.Count, home.Team.Colleagues.Count);
        }

        [Fact]
        public void TareaDelMes_CuentaDeQueSeTrata_YSePuedeHacerSinEsperarElPlazo()
        {
            LifeSession session = Working();
            string id = LaterTask(session);

            WorkHomeView home = new LifePresenter(session).WorkHome()!;

            Assert.Equal(id, home.Task!.Id);
            Assert.NotEmpty(home.TaskStory);
            Assert.DoesNotContain("{", home.TaskStory);
            Assert.True(home.CanDoTask);
        }

        [Fact]
        public void HacerLaTareaAhora_AbreSuMomento_YAlElegirQuedaHecha()
        {
            LifeSession session = Working();
            string id = LaterTask(session);

            Assert.True(session.StartWorkTask());

            Assert.Contains("bug_produccion", session.Pending!.EventId);
            session.Choose(session.Pending.AvailableOptions[0]);
            Assert.True(session.World.Player.Job!.Tasks.Single(t => t.Id == id).Done);
            Assert.Null(new LifePresenter(session).WorkHome()!.Task);
        }

        [Fact]
        public void HacerLaTareaAhora_SinTareaPendiente_NoAbreNada()
        {
            LifeSession session = Working();
            session.World.Player.Job!.Tasks.Clear();

            Assert.False(session.StartWorkTask());
            Assert.Null(session.Pending);
        }

        [Fact]
        public void Empresa_ElAumentoCerradoDiceDesdeCuandoSePuede()
        {
            LifeSession session = Working();
            session.World.Player.Job!.MonthsInJob = 4;
            var presenter = new LifePresenter(session);

            WorkAskView raise = presenter.WorkCompany()!.Asks.Single(a => a.EventId == Raise);

            Assert.False(raise.Open);
            Assert.Contains("4", raise.Note);
        }

        [Fact]
        public void Empresa_ElAumentoSeAbreALosSeisMeses()
        {
            LifeSession session = Working();
            session.World.Player.Job!.MonthsInJob = 8;

            WorkAskView raise = new LifePresenter(session).WorkCompany()!.Asks.Single(a => a.EventId == Raise);

            Assert.True(raise.Open);
        }

        [Fact]
        public void Empresa_RecienPedidoElAumento_DiceQueFueHacePoco()
        {
            LifeSession session = Working();
            session.World.Player.Job!.MonthsInJob = 8;
            Assert.True(session.Request(Raise));
            session.Choose(session.Pending!.AvailableOptions[session.Pending.AvailableOptions.Count - 1]);

            WorkAskView raise = new LifePresenter(session).WorkCompany()!.Asks.Single(a => a.EventId == Raise);

            Assert.False(raise.Open);
            Assert.Equal(session.Text("ui.trabajo.pedir.hace_poco"), raise.Note);
        }

        [Fact]
        public void Empresa_RenunciarVaAlFinal_YMarcadaComoSeria()
        {
            WorkCompanyView company = new LifePresenter(Working()).WorkCompany()!;

            Assert.Equal(Quit, company.Asks.Last().EventId);
            Assert.True(company.Asks.Last().Serious);
            Assert.All(company.Asks.Take(company.Asks.Count - 1), a => Assert.False(a.Serious));
        }

        [Fact]
        public void Empresa_TieneCosasParaHacerConTuTiempoLibre()
        {
            LifeSession session = Working();
            var presenter = new LifePresenter(session);

            WorkCompanyView company = presenter.WorkCompany()!;

            Assert.True(company.Deeds.Count >= 3);
            DoableActionView course = company.Deeds.Single(d => d.Id == "accion.pega.curso");
            int smarts = session.World.Player.Stats.Smarts;
            presenter.DoAction(course.Id, course.PersonId);
            Assert.True(session.World.Player.Stats.Smarts >= smarts);
        }

        [Theory]
        [InlineData("Salió un aviso. {persona} quiere todo listo.", "Salió un aviso. Tu jefa Camila quiere todo listo.")]
        [InlineData("{persona} te llama.", "Tu jefa Camila te llama.")]
        [InlineData("¿Y ahora? {persona} te mira.", "¿Y ahora? Tu jefa Camila te mira.")]
        [InlineData("Se acerca {persona} y te habla.", "Se acerca tu jefa Camila y te habla.")]
        [InlineData("Bueno... {persona} no dice nada.", "Bueno... tu jefa Camila no dice nada.")]
        public void QuienAparece_AlEmpezarLaFrase_VaConMayuscula(string text, string expected)
        {
            Assert.Equal(expected, LifePresenter.WithPerson(text, "tu jefa Camila"));
        }

        /// <summary>Avanza meses enteros, como en el juego, respondiendo lo que salga, hasta parar al empezar un mes.</summary>
        private static void NextMonth(LifeSession session)
        {
            session.AdvancePeriod(session.World.Date.WeeksToNextMonth);
            for (int moment = 0; moment < 40 && session.Pending != null; moment++)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }
        }

        [Fact]
        public void AvanzandoMesAMes_AlEmpezarElMes_YaEstaLaTareaNueva_YNoLaDelMesPasado()
        {
            LifeSession session = Working();
            var presenter = new LifePresenter(session);
            int seen = 0;
            for (int month = 0; month < 6 && session.World.Player.IsAlive; month++)
            {
                NextMonth(session);
                if (!session.World.Date.IsFirstWeekOfMonth || session.World.Player.Job?.Position?.AreaId != Development)
                {
                    continue;
                }

                WorkHomeView home = presenter.WorkHome()!;
                Assert.NotNull(home.Task);
                Assert.True(home.CanDoTask);
                seen++;
            }

            Assert.True(seen > 0);
        }

        [Fact]
        public void TareaHechaAlEmpezarElMes_NoVuelveASalirEnElMismoMes_NiAlGuardarYCargar()
        {
            LifeSession session = Working();
            NextMonth(session);
            Assert.True(session.World.Date.IsFirstWeekOfMonth);
            Assert.True(session.StartWorkTask());
            session.Choose(session.Pending!.AvailableOptions[0]);
            string done = session.World.Player.Job!.Tasks.Single().Id;

            LifeSession loaded = LifeSession.LoadFromBytes(RepoPacks.Content, session.SaveToBytes());
            loaded.Advance(1);

            Assert.Equal(done, loaded.World.Player.Job!.Tasks.Single().Id);
            Assert.True(loaded.World.Player.Job.Tasks.Single().Done);
        }

        [Fact]
        public void PreguntarleATuJefa_DiceQueTeValora_NoQueTeQuiere()
        {
            LifeSession session = Working();
            string boss = WorkRules.Boss(session.World, session.World.Player)!.FirstName;

            DoableActionView ask = new LifePresenter(session).WorkCompany()!.Deeds.Single(d => d.Id == "accion.pega.preguntar_como_vas");

            Assert.Contains(ask.Gives, g => g.IsGood && g.Label == boss + " te valora más");
        }

        // ─── Ajustes tras comparar con los bocetos (27-12-2026) ───

        [Fact]
        public void Pedir_TodoLlevaSuDibujo_YRenunciarUnaPuerta()
        {
            WorkCompanyView company = new LifePresenter(Working()).WorkCompany()!;

            Assert.All(company.Asks, a => Assert.False(string.IsNullOrEmpty(a.Icon), a.EventId));
            Assert.Equal("puerta", company.Asks.Single(a => a.EventId == Quit).Icon);
        }

        [Fact]
        public void TodoLoQueElJugadorPuedePedir_TraeUnDibujoQueExiste()
        {
            string icons = System.IO.File.ReadAllText(System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(RepoPacks.Directory)!, "unity", "Assets", "MistakesLife", "Scripts", "Icons.cs"));

            foreach (EventDefinition e in RepoPacks.Content.Events.Where(e => e.OnRequest != null))
            {
                Assert.True(e.OnRequest!.Icon != null, $"{e.Id}: su a_pedido no trae \"icono\" (toda acción lleva ícono).");
                Assert.True(icons.Contains("case \"accion." + e.OnRequest.Icon + "\":"), $"{e.Id}: Icons.cs no dibuja accion.{e.OnRequest.Icon}.");
            }
        }

        [Theory]
        [InlineData(70, 0, "Le caes bien")]
        [InlineData(80, 0, "Te quiere")]
        [InlineData(10, 0, "Te evita")]
        [InlineData(70, 60, "Molest")]
        [InlineData(40, 0, null)]
        public void Equipo_DiceComoSeSienteContigoCadaColega(int affection, int resentment, string? word)
        {
            LifeSession session = Working();
            Character player = session.World.Player;
            Character mate = WorkRules.Colleagues(session.World, player).First();
            Relationship feelings = RelationshipRules.Edit(session.World, mate, player);
            feelings.Affection = affection;
            feelings.Resentment = resentment;

            string? feeling = new LifePresenter(session).Team()!.Colleagues.Single(c => c.Id == mate.Id).Feeling;

            if (word == null)
            {
                Assert.Null(feeling);
            }
            else
            {
                Assert.StartsWith(word, feeling);
            }
        }

        /// <summary>Lo deja en el cargo inicial de Desarrollo, con esos meses y ese desempeño.</summary>
        private static string? NextStep(int months, int performance)
        {
            LifeSession session = Working();
            Job job = session.World.Player.Job!;
            CareerPositionDefinition first = RepoPacks.Content.GetCareer("carrera.software").Positions.First();
            job = CareerLadder.Place(session.World.Player, job.Kind, job.BaseSalary, 1, RepoPacks.Content.Careers.SelectMany(c => c.Areas).Single(a => a.Id == Development), first);
            job.MonthsInPosition = months;
            job.Performance = performance;
            return new LifePresenter(session).Team()!.NextStep;
        }

        [Fact]
        public void Medidor_ConElTiempoCumplido_DiceQueAlLlegarA100TePuedeAscender() =>
            Assert.Equal("Al llegar a 100 te puede ascender.", NextStep(18, 62));

        [Fact]
        public void Medidor_SinElTiempoEnElCargo_DiceCuantoFalta() =>
            Assert.Equal("Para ascender: llegar a 100 y 6 meses más en tu cargo.", NextStep(12, 62));

        [Fact]
        public void Medidor_En100SinElTiempo_SoloFaltaElTiempo() =>
            Assert.Equal("Te puede ascender en 6 meses más.", NextStep(12, 100));

        [Fact]
        public void Medidor_EnLaCima_LoDice()
        {
            LifeSession session = Working();
            Job job = session.World.Player.Job!;
            CareerPositionDefinition top = RepoPacks.Content.GetCareer("carrera.software").Positions.First(p => p.IsTop && !p.ByBoard);
            CareerLadder.Place(session.World.Player, job.Kind, job.BaseSalary, 1, RepoPacks.Content.Careers.SelectMany(c => c.Areas).Single(a => a.Id == Development), top);

            Assert.Equal("Ya estás en lo más alto de tu carrera.", new LifePresenter(session).Team()!.NextStep);
        }

        [Fact]
        public void Empresa_SuDibujoEsElDeSuRubro()
        {
            LifeSession session = Working();
            Job job = session.World.Player.Job!;
            StockMarketDefinition market = StockMarketRules.For(RepoPacks.Content, session.World.Player)!;
            StockMarketRules.Ensure(session.World, RepoPacks.Content, "pais.chile");
            StockQuote forest = session.World.StockMarketOf("pais.chile")!.Quotes.Values.First(q => q.CompanyId != null && market.Instruments.Single(i => i.Id == q.InstrumentId).SectorId == "bolsa.rubro.forestal");

            job.CompanyId = forest.CompanyId;
            Assert.Equal("🌲", new LifePresenter(session).WorkHome()!.Icon);

            job.CompanyId = null;
            Assert.Equal("💻", new LifePresenter(session).WorkHome()!.Icon);
        }
    }
}
