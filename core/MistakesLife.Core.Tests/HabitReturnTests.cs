using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Idea 42 de Vida ágil (aprobada por Isaias el 10-12-2026): la costumbre que vuelve. Lo que repites
    /// con alguien deja una semilla que años después vuelve como momento.
    /// </summary>
    public class HabitReturnTests
    {
        private const string Event = "evento.juntarse_con_amigos";
        private const int NoGo = 1;
        private const string Seed = "semilla.costumbre.amigo_nunca";

        private static LifeSession At20(ulong seed)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            foreach (PendingEvent pending in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(pending);
            }

            return session;
        }

        private static void ChooseWith(LifeSession session, int option, Character person)
        {
            World world = session.World;
            world.AddPendingEvent(new PendingEvent(Event, world.PlayerId, world.Date, null, new[] { 0, 1 }.ToList(), person.Id));
            session.Choose(option);
        }

        private static int Planted(World world, int witness) =>
            world.Seeds.All.Count(s => s.TypeId == Seed && s.OwnerId == world.PlayerId && s.HasWitness(witness));

        [Fact]
        public void LaCostumbreQueVuelve_SePlantaAlRepetirConLaMismaPersona_UnaSolaVez()
        {
            LifeSession session = At20(4);
            World world = session.World;
            Character friend = world.GetCharacter(world.Player.MotherId!.Value);
            int times = session.Content.GetEvent(Event).Options[NoGo].HabitReturn!.Times;

            for (int i = 1; i < times; i++)
            {
                ChooseWith(session, NoGo, friend);
            }

            Assert.Equal(0, Planted(world, friend.Id));
            ChooseWith(session, NoGo, friend);
            Assert.Equal(1, Planted(world, friend.Id));
            ChooseWith(session, NoGo, friend);
            Assert.Equal(1, Planted(world, friend.Id));
        }

        [Fact]
        public void LaCostumbreQueVuelve_ConOtraPersonaOOtraOpcion_NoCuenta()
        {
            LifeSession session = At20(4);
            World world = session.World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Character father = world.GetCharacter(world.Player.FatherId ?? world.Player.MotherId!.Value);
            int times = session.Content.GetEvent(Event).Options[NoGo].HabitReturn!.Times;

            for (int i = 0; i < times - 1; i++)
            {
                ChooseWith(session, NoGo, mother);
            }

            ChooseWith(session, 0, mother);
            if (father.Id != mother.Id)
            {
                ChooseWith(session, NoGo, father);
            }

            Assert.Equal(0, Planted(world, mother.Id));
        }

        [Fact]
        public void LaCostumbreQueVuelve_DecididaPorLaCostumbre_TambienCuenta()
        {
            LifeSession session = At20(4);
            World world = session.World;
            Character friend = world.GetCharacter(world.Player.MotherId!.Value);
            int times = session.Content.GetEvent(Event).Options[NoGo].HabitReturn!.Times;
            for (int i = 0; i < times - 1; i++)
            {
                world.RecordEvent(new EventRecord(world.Date, Event, world.PlayerId, NoGo, friend.Id, byHabit: true));
            }

            ChooseWith(session, NoGo, friend);

            Assert.Equal(1, Planted(world, friend.Id));
        }

        [Fact]
        public void CadaCostumbreQueVuelve_TieneSuMomentoConLugar()
        {
            ContentDatabase content = RepoPacks.Content;
            var habits = content.Events.SelectMany(e => e.Options.Where(o => o.HabitReturn != null).Select(o => o.HabitReturn!)).ToList();

            Assert.True(habits.Count >= 4);
            foreach (HabitReturnDefinition habit in habits)
            {
                Assert.NotNull(habit.CompiledPlant);
                Assert.Contains(content.Events, e => e.SeedType == habit.SeedId && e.Place != null);
            }
        }
    }
}
