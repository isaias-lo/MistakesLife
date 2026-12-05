using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5, ideas 11 y 18: los estados con su causa (lo que hoy te mueve las barras, de qué
    /// decisión viene, cuánto lleva y cómo se va) y las barras que muestran cuánto cambiaron
    /// desde que empezó el mes. Todo se cuenta en meses, nunca en días.
    /// </summary>
    public class StatusTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, sin hijos ni duelos, con un horario vacío.</summary>
        private static LifeSession Adult()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Job = null;
            player.Studies = null;
            player.Griefs.Clear();
            player.Money = 100000;
            player.MonthsInRed = 0;
            player.Stats.Health = 80;
            player.Routine = new Routine("prueba");
            return session;
        }

        [Fact]
        public void ConPega_ElEstadoDiceDeDondeViene_CuantoLlevaEnMeses_YCuantaEnergiaTeQuita()
        {
            LifeSession session = Adult();
            session.World.Player.Job = new Job(JobKind.Employee, 600000m, 1) { MonthsInJob = 3 };

            StatusView work = new LifePresenter(session).Statuses().Single(s => s.Id == "trabajo");

            Assert.Equal("Jornada de trabajo", work.Title);
            Assert.Equal("−energía", work.Effect);
            Assert.False(work.Good);
            Assert.Equal("Tienes un trabajo con su jornada.", work.Cause);
            Assert.Equal("3 meses", work.Since);
            Assert.Equal("Si dejas ese trabajo.", work.Ends);
            Assert.Equal(("Energía −" + EnergyRules.Work, false), Assert.Single(work.Effects));
        }

        [Fact]
        public void CadaActividadDelHorario_EsUnEstado_ConLoQueAportaPorLasVecesQueEsta()
        {
            LifeSession session = Adult();
            Routine routine = session.World.Player.Routine!;
            for (int day = 0; day < Routine.Days; day++)
            {
                routine.Set(day, RoutineBlock.Night, "actividad.dormir_temprano");
            }

            StatusView sleep = new LifePresenter(session).Statuses().Single(s => s.Id == "horario.actividad.dormir_temprano");

            // Dormir temprano aporta energía 3, salud 1 y apariencia 1 cada noche: 7 noches.
            Assert.Equal("+energía", sleep.Effect);
            Assert.True(sleep.Good);
            Assert.Equal("Lo pusiste 7 veces en tu horario.", sleep.Cause);
            Assert.Equal("Dormir temprano", sleep.Title);
            Assert.Contains(("Energía +21", true), sleep.Effects);
            Assert.Contains(("Cuida tu salud con los meses", true), sleep.Effects);
            Assert.Equal(new[] { "energia", "salud", "apariencia" }, sleep.Bars);
        }

        [Fact]
        public void NadaAparece_SinCausa_LaEnergiaDeLosEstadosEsLaQueDejaTuVida()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            player.Job = new Job(JobKind.Employee, 600000m, 1);
            player.Stats.Health = 30;
            player.Routine!.Set(0, RoutineBlock.Night, "actividad.dormir_temprano");
            player.Routine.Set(1, RoutineBlock.Night, "actividad.tele");

            int fromStatuses = StatusRules.Current(world, Content, player)
                .SelectMany(s => s.Effects).Where(e => e.Bar == "energia").Sum(e => e.Points);
            int freeBlocks = player.Routine.Slots.Count(s => s == null) * EnergyRules.PerFreeBlock;

            Assert.Equal(EnergyRules.Target(world, Content, player), EnergyRules.Rested + freeBlocks + fromStatuses);
        }

        [Fact]
        public void MuereSuMama_ElDueloDiceQuienEra_YHastaCuandoDuraEnMeses()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            mother.Die(world.Date);
            GriefRules.Register(world, world.Player, mother, world.Date, world.Player.PartnerId);

            StatusView grief = new LifePresenter(session).Statuses().Single(s => s.Id == "duelo." + mother.Id);

            Assert.Equal("Duelo por " + mother.FirstName, grief.Title);
            Assert.Contains("tu mamá", grief.Cause);
            Assert.StartsWith("Con el tiempo, hacia ", grief.Ends);
            Assert.Contains(grief.Effects, e => e.Text.StartsWith("Tu felicidad no pasa de"));
            Assert.DoesNotContain("semana", grief.Ends);
            Assert.DoesNotContain("día", grief.Ends);
        }

        [Fact]
        public void AlEmpezarElMes_SeAnotanLasBarras_YLuegoSeVeCuantoCambiaron()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            player.Job = new Job(JobKind.Employee, 600000m, 1);
            new WeekCycle().Register(new StatusSystem(Content)).AdvanceWeeks(world, world.Date.WeeksToNextMonth);
            Assert.True(world.Date.IsFirstWeekOfMonth);
            new WeekCycle().Register(new StatusSystem(Content)).AdvanceWeeks(world, 1);

            Assert.Equal(player.Stats.Energy, player.BarsLastMonth["energia"]);
            Assert.True(player.StatusSince.ContainsKey("trabajo"));

            player.Stats.Energy -= 6;
            LifeBarView energy = new LifePresenter(session).LifeBars().Single(b => b.Id == "energia");

            Assert.Equal(-6, energy.Change);
            Assert.Equal("−6 este mes", energy.ChangeLabel);
        }

        [Fact]
        public void UnEstadoQueYaNoTienes_SeOlvida_AlEmpezarElMes()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            player.StatusSince["trabajo"] = world.Date.TotalWeeks;

            new WeekCycle().Register(new StatusSystem(Content)).AdvanceWeeks(world, world.Date.WeeksToNextMonth + 1);

            Assert.False(player.StatusSince.ContainsKey("trabajo"));
        }

        [Fact]
        public void LosEstadosYLasBarrasDelMesPasado_SeGuardanConLaPartida()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.StatusSince["horario.actividad.tele"] = 1234;
            player.BarsLastMonth["salud"] = 61;

            Character loaded = LifeSession.Load(Content, session.SaveToText()).World.Player;

            Assert.Equal(1234, loaded.StatusSince["horario.actividad.tele"]);
            Assert.Equal(61, loaded.BarsLastMonth["salud"]);
        }

        [Fact]
        public void SinBarrasAnotadas_NoSeInventaUnCambio()
        {
            LifeSession session = Adult();
            session.World.Player.BarsLastMonth.Clear();

            Assert.All(new LifePresenter(session).LifeBars(), b =>
            {
                Assert.Null(b.Previous);
                Assert.Empty(b.ChangeLabel);
            });
        }
    }
}
