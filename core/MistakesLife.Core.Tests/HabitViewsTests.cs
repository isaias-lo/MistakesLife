using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Ideas 38, 41 y 44 de Vida ágil (aprobadas por Isaias el 10-12-2026): la racha de tu costumbre con
    /// una persona, tu año por costumbre y el resumen de la costumbre que baja como aviso.
    /// </summary>
    public class HabitViewsTests
    {
        private static LifePresenter Agile(ulong seed)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            session.StartWithPace(LifePace.Agile);
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            foreach (PendingEvent pending in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(pending);
            }

            return new LifePresenter(session);
        }

        /// <summary>Un momento de rutina de dos o más opciones que pasa con alguien.</summary>
        private static EventDefinition RoutineWithSomeone(LifePresenter presenter) =>
            presenter.Session.Content.Events.First(e => e.Options.Count >= 2 && e.With == "madre" && !HabitRules.StopsInAgile(e, false));

        [Fact]
        public void TuAnoPorCostumbre_CuentaLoQueDecidioConQuienYLoQueMasRepetiste()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            GameDate start = new GameDate((world.Date.Year - 1) * GameDate.WeeksPerYear);
            world.RecordEvent(new EventRecord(start, routine.Id, world.PlayerId, 1, mother));
            world.RecordEvent(new EventRecord(start.AddWeeks(4), routine.Id, world.PlayerId, 1, mother, byHabit: true));
            world.RecordEvent(new EventRecord(start.AddWeeks(8), routine.Id, world.PlayerId, 1, mother, byHabit: true));
            world.RecordEvent(new EventRecord(start.AddWeeks(12), routine.Id, world.PlayerId, 0, null, byHabit: true));

            HabitYearView year = presenter.HabitYear(start.Year)!;

            Assert.Equal(3, year.Total);
            Assert.Equal("cosas que hiciste por costumbre", year.TotalLabel);
            Assert.Equal(mother, year.People[0].PersonId);
            Assert.StartsWith("Con ", year.People[0].Name);
            Assert.Equal("2 veces", year.People[0].TimesLabel);
            Assert.Equal("Tú solo", year.People[1].Name);
            Assert.Equal(world.PlayerId, year.People[1].PersonId);
            Assert.False(string.IsNullOrWhiteSpace(year.TopChoice));
            Assert.DoesNotContain("opcion.", year.TopChoice);
            Assert.Equal("2 veces", year.TopChoiceTimes);
            Assert.Equal(2, year.AsLastTime);
            Assert.Equal(1, year.ByNature);
        }

        [Fact]
        public void TuAnoPorCostumbre_SinNadaPorCostumbre_NoLlega()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;

            Assert.Null(presenter.HabitYear(world.Player.BirthDate.Year - 1));
        }

        [Fact]
        public void TuAnoPorCostumbre_EnUnaVidaAgil_CuentaLoMismoQueElCapitulo()
        {
            LifePresenter presenter = Agile(11);
            for (int i = 0; i < 24; i++)
            {
                while (presenter.Session.Pending != null)
                {
                    presenter.Choose(0);
                }

                presenter.AdvanceMonth();
            }

            int year = presenter.Session.World.Date.Year - 1;
            HabitYearView? card = presenter.HabitYear(year);
            Assert.NotNull(card);
            Assert.Equal(presenter.HabitLines(year).Count, card!.Total);
            Assert.Equal(card.Total, card.AsLastTime + card.ByNature);
            Assert.True(card.People.Count <= LifePresenter.HabitYearPeople);
            Assert.Equal(card.People.OrderByDescending(p => p.Times).Select(p => p.Times), card.People.Select(p => p.Times));
        }

        [Fact]
        public void LaRacha_CuentaLasVecesSeguidasYSeRompeCuandoDecidesTu()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            GameDate start = world.Date.AddWeeks(-40);
            world.RecordEvent(new EventRecord(start, routine.Id, world.PlayerId, 0, mother, byHabit: true));
            Assert.Null(presenter.HabitStreak(mother));

            world.RecordEvent(new EventRecord(start.AddWeeks(4), routine.Id, world.PlayerId, 0, mother, byHabit: true));
            world.RecordEvent(new EventRecord(start.AddWeeks(8), routine.Id, world.PlayerId, 0, mother, byHabit: true));
            HabitStreakView streak = presenter.HabitStreak(mother)!;
            Assert.Equal(3, streak.Times);
            Assert.DoesNotContain("opcion.", streak.Choice);
            Assert.EndsWith("seguidas", streak.Label);

            // Decides tú: la racha se rompe.
            world.RecordEvent(new EventRecord(start.AddWeeks(12), routine.Id, world.PlayerId, 0, mother));
            Assert.Null(presenter.HabitStreak(mother));
        }

        [Fact]
        public void LaRacha_QueCruzaAnos_SeCuentaEnAnos()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            for (int years = 3; years >= 1; years--)
            {
                world.RecordEvent(new EventRecord(world.Date.AddWeeks(-years * GameDate.WeeksPerYear), routine.Id, world.PlayerId, 1, mother, byHabit: true));
            }

            Assert.Equal("3 años seguidos", presenter.HabitStreak(mother)!.Label);
        }

        [Fact]
        public void LaRacha_DeHaceMuchosAnos_YaNoEsTuCostumbre()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            GameDate old = world.Date.AddWeeks(-(LifePresenter.HabitStreakRecentWeeks + 20));
            world.RecordEvent(new EventRecord(old, routine.Id, world.PlayerId, 0, mother, byHabit: true));
            world.RecordEvent(new EventRecord(old.AddWeeks(4), routine.Id, world.PlayerId, 0, mother, byHabit: true));

            Assert.Null(presenter.HabitStreak(mother));
        }

        [Fact]
        public void ElResumen_BajaUnaVezConLoQueDecidioLaCostumbre()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);

            // La primera vez solo anota lo que ya había.
            Assert.DoesNotContain(presenter.TakeNotices(), n => n.AppId == LifePresenter.HabitAppId);

            new Simulation.WeekCycle().AdvanceWeeks(world, 1, out _);
            world.RecordEvent(new EventRecord(world.Date, routine.Id, world.PlayerId, 0, mother, byHabit: true));
            world.RecordEvent(new EventRecord(world.Date, routine.Id, world.PlayerId, 1, null, byHabit: true));

            int fresh = presenter.RecentHabits(1).Count;
            NoticeView notice = presenter.TakeNotices().Single(n => n.AppId == LifePresenter.HabitAppId);
            Assert.Equal("Tu costumbre", notice.AppName);
            Assert.Equal(fresh + " cosas", notice.CountLabel);
            Assert.True(notice.IsGroup);
            Assert.All(notice.Lines, l => Assert.NotNull(l.PersonId));
            if (fresh == 2)
            {
                // Lo más nuevo arriba.
                Assert.Equal(new int?[] { world.PlayerId, mother }, notice.Lines.Select(l => l.PersonId));
                Assert.Equal("Tú", notice.Lines[0].From);
            }

            // Ya avisado: no vuelve a bajar.
            Assert.DoesNotContain(presenter.TakeNotices(), n => n.AppId == LifePresenter.HabitAppId);
        }

        [Fact]
        public void DecidoYoDesdeAhora_LaCostumbreYaNoLoToma()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            EventDefinition routine = RoutineWithSomeone(presenter);
            Characters.Character player = world.Player;

            Assert.True(HabitRules.DecidedByHabit(world, routine, player, null));
            presenter.Session.SetDecideYourself(routine.Id, true);
            Assert.False(HabitRules.DecidedByHabit(world, routine, player, null));
            presenter.Session.SetDecideYourself(routine.Id, false);
            Assert.True(HabitRules.DecidedByHabit(world, routine, player, null));
        }

        [Fact]
        public void ConEstrella_LoQuePasaConEsaPersonaTeDetiene()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);

            presenter.Session.SetPausePerson(mother, true);

            Assert.True(presenter.IsPaused(mother));
            Assert.False(HabitRules.DecidedByHabit(world, routine, world.Player, null, mother));
            Assert.True(HabitRules.DecidedByHabit(world, routine, world.Player, null, null));
        }

        [Fact]
        public void TusCostumbres_ListaLoQueDecideLaCostumbreYLoQueDecidesTu()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            world.RecordEvent(new EventRecord(world.Date.AddWeeks(-8), routine.Id, world.PlayerId, 0, mother, byHabit: true));
            world.RecordEvent(new EventRecord(world.Date.AddWeeks(-4), routine.Id, world.PlayerId, 0, mother, byHabit: true));

            HabitItemView item = presenter.YourHabits().Single(h => h.EventId == routine.Id);
            Assert.Equal("2 veces por costumbre", item.TimesLabel);
            Assert.Equal(mother, item.PersonId);
            Assert.False(item.DecideYourself);
            Assert.StartsWith("La última vez: ", item.LastLabel);
            Assert.DoesNotContain("opcion.", item.Choice);

            presenter.Session.SetDecideYourself(routine.Id, true);
            Assert.True(presenter.YourHabits().Single(h => h.EventId == routine.Id).DecideYourself);
        }

        [Fact]
        public void TusCostumbresYEstrellas_SeGuardan()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition routine = RoutineWithSomeone(presenter);
            presenter.Session.SetDecideYourself(routine.Id, true);
            presenter.Session.SetPausePerson(mother, true);

            World loaded = LifeSession.Load(RepoPacks.Content, presenter.Session.SaveToText()).World;

            Assert.Contains(routine.Id, loaded.DecideYourself);
            Assert.Contains(mother, loaded.PausePeople);
        }
    }
}
