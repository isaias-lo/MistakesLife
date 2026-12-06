using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Tu año en cifras y tú hace cinco años (ideas 25 y 27): el libro de años y lo que se muestra.</summary>
    public class YearInNumbersTests
    {
        private static LifePresenter NewGame() => new LifePresenter(new LifeSession(RepoPacks.Content, 7));

        /// <summary>Lleva la partida hasta la primera semana de enero, <paramref name="years"/> eneros más adelante; devuelve ese año.</summary>
        private static int GoToJanuary(World world, int years)
        {
            int target = world.Date.Year + years;
            while (world.Date.Year < target || world.Date.WeekOfYear != 1)
            {
                world.AdvanceWeek();
            }

            return target;
        }

        [Fact]
        public void Mover_Plata_SumaLoGanadoYGastado_PeroNoLoQueSoloCambiaDeLugar()
        {
            Character player = NewGame().Session.World.Player;
            GameDate today = GameDate.Start;

            player.Move(today, PayrollSystem.SalaryMovement, 800000m);
            player.Move(today, "vivienda.pieza", -200000m);
            player.Move(today, SavingsRules.DepositMovement, -100000m);
            player.Move(today, ConsumerLoanRules.LoanMovement, 500000m);
            player.Move(today, SigningRules.DownPaymentMovement, -300000m);

            Assert.Equal(800000m, player.YearEarned);
            Assert.Equal(200000m, player.YearSpent);
        }

        [Fact]
        public void AlEmpezarElAno_SeCierraElAnterior_ConSuSueldoYSuIndice_YSeEmpiezaDeCero()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            int year = GoToJanuary(world, 1);
            Character player = world.Player;
            player.YearEarned = 9000000m;
            player.YearSpent = 7000000m;
            player.Job = new Job(JobKind.Employee, 900000m, 1);
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 900000m, new[] { new PayslipLine("descuento.chile.afp", 150000m) }, 900000m);

            new YearBookSystem().Tick(world, new WeekContext(world.Date, world.Random.Fork("prueba")));

            YearRecord record = Assert.Single(player.YearBook);
            Assert.Equal(year - 1, record.Year);
            Assert.Equal(9000000m, record.Earned);
            Assert.Equal(7000000m, record.Spent);
            Assert.Equal(750000m, record.MonthlyPay);
            Assert.True(record.PriceIndex > 0);
            Assert.Equal(0m, player.YearEarned);
            Assert.Equal(0m, player.YearSpent);
        }

        [Fact]
        public void SinPlataQueSeMoviera_ElAnoNoSeAnota()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            GoToJanuary(world, 1);

            new YearBookSystem().Tick(world, new WeekContext(world.Date, world.Random.Fork("prueba")));

            Assert.Empty(world.Player.YearBook);
        }

        [Fact]
        public void TuAnoEnCifras_EnEnero_DiceLoQueGanasteGastasteYConQuienMasViviste()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            Character player = world.Player;
            int now = GoToJanuary(world, 1);
            player.YearBook.Add(new YearRecord(now - 1, 9000000m, 7500000m, 0, 1));
            int mother = player.MotherId!.Value;
            GameDate lastYear = world.Date.AddWeeks(-10);
            world.RecordEvent(new EventRecord(lastYear, "evento.prueba", player.Id, 0, mother));
            world.RecordEvent(new EventRecord(lastYear.AddWeeks(2), "evento.prueba", player.Id, 0, mother));

            YearInNumbersView year = presenter.YearInNumbers()!;

            Assert.Equal(now - 1, year.Year);
            Assert.Equal(new[] { "Ganaste", "Gastaste", "Te quedó" }, year.Money.Select(l => l.Label));
            Assert.Equal("$1.500.000", year.Money[2].Value);
            Assert.Equal(1, year.Money[2].Tone);
            YearLineView seen = year.Life.First();
            Assert.Equal("Con quién más viviste", seen.Label);
            Assert.Equal(world.GetCharacter(mother).FirstName + " · 2 momentos juntos", seen.Value);
            Assert.StartsWith("Año " + (now - 1) + " · tenías ", year.Kicker);
        }

        [Fact]
        public void TuAnoEnCifras_ConGastosDeMas_LoDiceEnRojo_YFueraDeEneroNoHay()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            int now = GoToJanuary(world, 1);
            world.Player.YearBook.Add(new YearRecord(now - 1, 5000000m, 6200000m, 0, 1));

            YearLineView last = presenter.YearInNumbers()!.Money.Last();
            Assert.Equal("Gastaste de más", last.Label);
            Assert.Equal("$1.200.000", last.Value);
            Assert.Equal(-1, last.Tone);

            for (int i = 0; i < 6; i++)
            {
                world.AdvanceWeek();
            }

            Assert.Null(presenter.YearInNumbers());
        }

        [Fact]
        public void TuHaceCincoAnos_ComparaTuSueldoConElDeEntonces_DescontandoLaInflacion()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            int now = GoToJanuary(world, 1);
            Character player = world.Player;
            double index = world.EconomyOf(player.Residence!.CountryId)!.PriceIndex;
            player.YearBook.Add(new YearRecord(now - LifePresenter.PastYears, 6000000m, 5000000m, 400000m, index / 1.25));
            player.Job = new Job(JobKind.Employee, 700000m, 1);
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 700000m, new[] { new PayslipLine("descuento.chile.afp", 100000m) }, 700000m);

            PayslipView payslip = presenter.Payslip()!;

            Assert.Equal("Hace 5 años ganabas $400.000; hoy $600.000", payslip.PastLabel);
            Assert.Equal("Con la inflación, lo de entonces es $500.000 de hoy: ganas 20 % más", payslip.PastNote);
            Assert.Equal(1, payslip.PastDirection);
        }

        [Fact]
        public void TuHaceCincoAnos_SinSueldoEntonces_NoSeMuestra()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            int now = GoToJanuary(world, 1);
            Character player = world.Player;
            player.YearBook.Add(new YearRecord(now - LifePresenter.PastYears, 100000m, 90000m, 0, 1));
            player.Job = new Job(JobKind.Employee, 700000m, 1);
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 700000m, new[] { new PayslipLine("descuento.chile.afp", 100000m) }, 700000m);

            Assert.Equal(string.Empty, presenter.Payslip()!.PastLabel);
        }

        [Fact]
        public void Guardar_ConservaElLibroDeAnosYLoQueVaDelAno()
        {
            var session = new LifeSession(RepoPacks.Content, 7);
            Character player = session.World.Player;
            player.YearBook.Add(new YearRecord(2, 100m, 50m, 30m, 1.1));
            player.YearEarned = 70m;
            player.YearSpent = 20m;

            Character after = LifeSession.Load(RepoPacks.Content, session.SaveToText()).World.Player;

            YearRecord record = Assert.Single(after.YearBook);
            Assert.Equal((2, 100m, 50m, 30m, 1.1), (record.Year, record.Earned, record.Spent, record.MonthlyPay, record.PriceIndex));
            Assert.Equal(70m, after.YearEarned);
            Assert.Equal(20m, after.YearSpent);
        }
    
        [Fact]
        public void LaPrimeraSemanaDeEnero_AntesDeCerrarElLibro_YaMuestraLaPlataDelAnoQueTermino()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var presenter = new LifePresenter(session);
            World world = session.World;
            while (world.Date.WeekOfYear != 1 || world.Date.Year == world.Player.BirthDate.Year)
            {
                world.AdvanceWeek();
            }

            int now = world.Date.Year;
            Assert.DoesNotContain(world.Player.YearBook, r => r.Year == now - 1);
            world.Player.YearEarned = 900000m;
            world.Player.YearSpent = 400000m;

            YearInNumbersView year = presenter.YearInNumbers()!;

            Assert.Equal(new[] { "Ganaste", "Gastaste", "Te quedó" }, year.Money.Select(l => l.Label));
            Assert.Equal("$500.000", year.Money.Last().Value);
        }
    }
}
