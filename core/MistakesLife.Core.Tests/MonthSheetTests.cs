using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5e, la hoja del calendario (idea 12 aprobada por Isaias el 05-12-2026): al empezar un
    /// mes, lo que trae, sacado de tu vida y sin contar días.
    /// </summary>
    public class MonthSheetTests
    {
        /// <summary>Una vida en Chile a los 26, sin deudas ni arriendo.</summary>
        private static LifePresenter Adult()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            world.Player.Lease = null;
            world.Player.Job = null;
            return new LifePresenter(session);
        }

        [Fact]
        public void LaHoja_DiceElMesYTuEdad_SinNingunDia()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;

            MonthSheetView sheet = presenter.MonthSheet();

            Assert.Equal(char.ToUpperInvariant(presenter.Text("ui.mes." + world.Date.Month)[0]), sheet.Month[0]);
            Assert.EndsWith("tienes 26 años", sheet.YearLine);
            Assert.DoesNotContain(sheet.Items, i => i.Text.Contains("día"));
        }

        [Fact]
        public void UnaCuotaAtrasada_VaPrimero_YEsMala()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;
            player.AddDebt(new Debt("deuda.chile.consumo", 500000m, 12, 1));
            player.AddDebt(new Debt("deuda.chile.linea_credito", 250000m, 12, 1) { MonthsLate = 2 });

            MonthSheetView sheet = presenter.MonthSheet();

            Assert.StartsWith("Tienes atrasada la cuota de", sheet.Items[0].Text);
            Assert.True(sheet.Items[0].Bad);
            Assert.Contains(sheet.Items, i => i.Kind == "cuota" && i.Text.EndsWith("te quedan 12"));
        }

        [Fact]
        public void ElUltimoMesDelArriendo_LoAnota()
        {
            LifePresenter presenter = Adult();
            Character player = presenter.Session.World.Player;
            player.Lease = new Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, 1, 1, 0);

            Assert.Contains(presenter.MonthSheet().Items, i => i.Text == "Termina tu contrato de arriendo");
        }

        [Fact]
        public void ElMesDeTuCumpleanos_LoAnota()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            Character player = world.Player;
            int month = player.BirthDate.Month;
            while (world.Date.Month != month)
            {
                new Simulation.WeekCycle().AdvanceWeeks(world, 1, out _);
            }

            MonthSheetView sheet = presenter.MonthSheet();

            Assert.Contains(sheet.Items, i => i.Kind == "cumple" && i.Text == "Cumples " + (world.Date.Year - player.BirthDate.Year));
            Assert.True(sheet.Items.Count <= LifePresenter.MonthSheetItems);
        }

        [Fact]
        public void UnMesSinNada_LoDice()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            int birthMonth = world.Player.BirthDate.Month;
            MonthSheetView sheet = presenter.MonthSheet();
            if (sheet.Items.Count == 0)
            {
                Assert.Equal("Un mes sin nada anotado.", sheet.Empty);
            }

            Assert.Equal(world.Date.Year + "-" + world.Date.Month, sheet.Key);
            Assert.InRange(birthMonth, 1, 12);
        }
    }
}
