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
    /// P4a, acuerdo con Isaias del 05-12-2026: Vida intensa y Vida ágil viven el mismo mundo con las
    /// mismas leyes. En Vida ágil la rutina la decide la costumbre (lo que elegiste tú antes o, si no,
    /// tus rasgos) y solo lo importante detiene el tiempo; el cambio de forma rige al cerrar el año.
    /// </summary>
    public class LifePaceTests
    {
        /// <summary>Una vida en Chile a los 20 años, con la forma de vivir pedida.</summary>
        private static LifePresenter At20(ulong seed, LifePace pace)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            session.StartWithPace(pace);
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            foreach (PendingEvent pending in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(pending);
            }

            return new LifePresenter(session);
        }

        /// <summary>Vive unos años mes a mes, respondiendo con la primera opción; devuelve los momentos que lo detuvieron.</summary>
        private static System.Collections.Generic.List<(EventDefinition Event, bool WithSeed)> Live(LifePresenter presenter, int months)
        {
            LifeSession session = presenter.Session;
            var stops = new System.Collections.Generic.List<(EventDefinition, bool)>();
            for (int i = 0; i < months && session.World.Player.IsAlive; i++)
            {
                while (session.Pending != null)
                {
                    PendingEvent pending = session.Pending;
                    stops.Add((session.Content.GetEvent(pending.EventId), pending.SeedId.HasValue));
                    presenter.Choose(0);
                }

                presenter.AdvanceMonth();
            }

            return stops;
        }

        [Fact]
        public void UnaVidaNueva_EsVidaIntensa()
        {
            var session = new LifeSession(RepoPacks.Content, 7, "pais.chile");

            Assert.Equal(LifePace.Intense, session.Pace);
            Assert.Null(session.NextPace);
        }

        [Fact]
        public void EnVidaAgil_SoloLoImportanteDetieneElTiempo_YLaRutinaVaPorCostumbre()
        {
            LifePresenter presenter = At20(11, LifePace.Agile);

            var stops = Live(presenter, 5 * 12);

            Assert.All(stops, s => Assert.True(HabitRules.StopsInAgile(s.Event, s.WithSeed), s.Event.Id));
            Assert.Contains(presenter.Session.World.EventHistory, r => r.ByHabit && r.CharacterId == presenter.Session.World.PlayerId);
            Assert.Empty(presenter.Session.Cards);
        }

        [Fact]
        public void EnVidaIntensa_LaRutinaTeDetiene_YNadaVaPorCostumbre()
        {
            LifePresenter presenter = At20(11, LifePace.Intense);

            var stops = Live(presenter, 5 * 12);

            Assert.Contains(stops, s => !HabitRules.StopsInAgile(s.Event, false) && !s.WithSeed);
            // Solo va por costumbre lo de la rutina con fecha que pasa antes del cierre del mes (estudiar
            // para la prueba anunciada, P4g): no puede esperar a que salga la tanda.
            Assert.DoesNotContain(presenter.Session.World.EventHistory, r => r.ByHabit
                && !presenter.Session.Content.GetEvent(r.EventId).Card && !presenter.Session.Content.GetEvent(r.EventId).DecidedOnTime);
        }

        [Fact]
        public void LaCostumbre_RepiteLoQueElegisteTu_LaUltimaVez()
        {
            LifePresenter presenter = At20(5, LifePace.Agile);
            World world = presenter.Session.World;
            EventDefinition routine = presenter.Session.Content.Events.First(e => e.Options.Count >= 3 && !HabitRules.StopsInAgile(e, false));
            world.RecordEvent(new EventRecord(world.Date, routine.Id, world.PlayerId, 2));
            var pending = new PendingEvent(routine.Id, world.PlayerId, world.Date, null, new[] { 0, 1, 2 }.ToList(), null);

            Assert.Equal(2, HabitRules.Choose(world, presenter.Session.Content, pending));

            // Lo que eligió la costumbre no cuenta como elección tuya.
            world.RecordEvent(new EventRecord(world.Date, routine.Id, world.PlayerId, 0, null, byHabit: true));
            Assert.Equal(2, HabitRules.Choose(world, presenter.Session.Content, pending));
        }

        [Fact]
        public void LoImportante_DetieneSiempre()
        {
            var keyDay = new EventDefinition { Id = "evento.a", KeyDay = true };
            var once = new EventDefinition { Id = "evento.b", Unique = true };
            var marked = new EventDefinition { Id = "evento.c", Important = true };
            var routine = new EventDefinition { Id = "evento.d" };

            Assert.True(HabitRules.StopsInAgile(keyDay, false));
            Assert.True(HabitRules.StopsInAgile(once, false));
            Assert.True(HabitRules.StopsInAgile(marked, false));
            Assert.True(HabitRules.StopsInAgile(routine, fromSeed: true));
            Assert.False(HabitRules.StopsInAgile(routine, false));
        }

        [Fact]
        public void CambiarLaForma_RigeAlCerrarElAno()
        {
            LifePresenter presenter = At20(3, LifePace.Intense);
            LifeSession session = presenter.Session;

            session.ChangePace(LifePace.Agile);
            Assert.Equal(LifePace.Intense, session.Pace);
            Assert.Equal(LifePace.Agile, session.NextPace);

            int year = session.World.Date.Year;
            for (int i = 0; i < 30 && session.World.Date.Year == year; i++)
            {
                while (session.Pending != null)
                {
                    presenter.Choose(0);
                }

                presenter.AdvanceMonth();
            }

            Assert.Equal(year + 1, session.World.Date.Year);
            Assert.Equal(LifePace.Agile, session.Pace);
            Assert.Null(session.NextPace);
        }

        [Fact]
        public void VolverAElegirLaQueRige_AnulaElCambio()
        {
            var session = new LifeSession(RepoPacks.Content, 7, "pais.chile");

            session.ChangePace(LifePace.Agile);
            session.ChangePace(LifePace.Intense);

            Assert.Null(session.NextPace);
        }

        [Fact]
        public void LaForma_ElCambio_YLoDeCostumbre_SeGuardanYVuelven()
        {
            LifePresenter presenter = At20(11, LifePace.Agile);
            Live(presenter, 12);
            presenter.Session.ChangePace(LifePace.Intense);
            int habits = presenter.Session.World.EventHistory.Count(r => r.ByHabit);
            Assert.True(habits > 0);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, presenter.Session.SaveToText());

            Assert.Equal(LifePace.Agile, loaded.Pace);
            Assert.Equal(LifePace.Intense, loaded.NextPace);
            Assert.Equal(habits, loaded.World.EventHistory.Count(r => r.ByHabit));
        }

        [Fact]
        public void ElCapitulo_CuentaLoQueHicistePorCostumbre()
        {
            LifePresenter presenter = At20(11, LifePace.Agile);
            Live(presenter, 3 * 12);
            World world = presenter.Session.World;
            int year = world.EventHistory.Last(r => r.ByHabit && r.CharacterId == world.PlayerId && r.ChosenOption.HasValue).Date.Year;

            ChapterView chapter = presenter.Chapter(year);

            Assert.NotEmpty(chapter.ByHabit);
            Assert.All(chapter.ByHabit, line =>
            {
                Assert.False(string.IsNullOrWhiteSpace(line.Choice));
                Assert.DoesNotContain("opcion.", line.Choice);
                Assert.Equal(line.AsLastTime ? "Como la última vez" : "Por cómo eres", line.Reason);
            });
        }

        [Fact]
        public void LoQuePasa_CuentaLoUltimoQueHizoTuCostumbre()
        {
            LifePresenter presenter = At20(11, LifePace.Agile);
            for (int i = 0; i < 60; i++)
            {
                while (presenter.Session.Pending != null)
                {
                    presenter.Choose(0);
                }

                int start = presenter.Session.World.Date.TotalWeeks;
                presenter.AdvanceMonth();
                int weeks = presenter.Session.World.Date.TotalWeeks - start;
                if (presenter.RecentHabits(weeks).Count > 0)
                {
                    Assert.All(presenter.RecentHabits(weeks), line => Assert.False(string.IsNullOrWhiteSpace(line.Month)));
                    Assert.All(presenter.RecentHabits(weeks), line => Assert.NotNull(line.PersonId));
                    return;
                }
            }

            Assert.Fail("En cinco años la costumbre no decidió nada.");
        }

        [Fact]
        public void SinAvanzar_NoHayNadaReciente()
        {
            LifePresenter presenter = At20(11, LifePace.Agile);

            Assert.Empty(presenter.RecentHabits(0));
        }
    }
}
