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
    /// Idea 43 de Vida ágil (aprobada por Isaias el 10-12-2026): la costumbre en 3D, la foto de lo que más
    /// hizo tu costumbre en el año, en su lugar y con quien estaba.
    /// </summary>
    public class HabitPhotoTests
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

        /// <summary>Un momento de rutina con tu mamá que pasa en un lugar con modelo 3D (no la sala de clases).</summary>
        private static EventDefinition OutingWithMother(ContentDatabase content) =>
            content.Events.First(e => e.With == "madre" && e.Options.Count >= 2 && !HabitRules.StopsInAgile(e, false)
                && e.Place != null && content.MapPlaceOfMoment(e.Place) is MapPlaceDefinition place
                && place.Open != MapPlaceDefinition.OpensStudies && place.Open != MapPlaceDefinition.OpensWork);

        [Fact]
        public void LaCostumbreEn3D_EsElLugarDeLoQueMasHizoConQuienEstaba()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition outing = OutingWithMother(presenter.Session.Content);
            GameDate start = new GameDate((world.Date.Year - 1) * GameDate.WeeksPerYear);
            world.RecordEvent(new EventRecord(start.AddWeeks(4), outing.Id, world.PlayerId, 0, mother, byHabit: true));
            world.RecordEvent(new EventRecord(start.AddWeeks(9), outing.Id, world.PlayerId, 0, mother, byHabit: true));

            YearPhotoView photo = presenter.HabitPhoto(start.Year)!;

            Assert.NotNull(photo.Scene);
            Assert.Equal(mother, photo.Scene!.Companion!.Id);
            Assert.True(photo.Scene.Player.IsPlayer);
            Assert.StartsWith("Por costumbre · ", photo.Caption);
        }

        [Fact]
        public void LaCostumbreEn3D_LoQueDecidisteTuNoCuenta()
        {
            LifePresenter presenter = Agile(3);
            World world = presenter.Session.World;
            int mother = world.Player.MotherId!.Value;
            EventDefinition outing = OutingWithMother(presenter.Session.Content);
            GameDate start = new GameDate((world.Date.Year - 1) * GameDate.WeeksPerYear);
            world.RecordEvent(new EventRecord(start.AddWeeks(4), outing.Id, world.PlayerId, 0, mother));

            Assert.Null(presenter.HabitPhoto(start.Year));
        }
    }
}
