using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-4 (Isaias, 22-12-2026): la depresión nace de la tristeza que dejan tus decisiones.</summary>
    public class SadnessTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        private static World Adult()
        {
            var session = new LifeSession(Content, 3);
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            return session.World;
        }

        private static double Number(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsNumber(expression);

        [Fact]
        public void MesesTristes_SumanConLaFelicidadBaja_YVuelvenACeroAlMejorar()
        {
            World world = Adult();
            world.Player.SadMonths = 0;
            world.Player.Stats.Happiness = StatusSystem.SadHappiness - 1;

            StatusSystem.TrackSadness(world.Player);
            StatusSystem.TrackSadness(world.Player);
            Assert.Equal(2, (int)Number(world, "jugador.meses_triste"));

            world.Player.Stats.Happiness = StatusSystem.SadHappiness;
            StatusSystem.TrackSadness(world.Player);
            Assert.Equal(0, world.Player.SadMonths);
        }

        [Fact]
        public void Depresion_SubeTresVecesConTresMesesTristes_YSeisConMedioAnio()
        {
            World world = Adult();
            world.Player.SadMonths = 0;
            double happy = Number(world, "jugador.riesgo_enfermedad('diagnostico.depresion')");
            world.Player.SadMonths = 3;
            double sad = Number(world, "jugador.riesgo_enfermedad('diagnostico.depresion')");
            world.Player.SadMonths = 6;
            double longSad = Number(world, "jugador.riesgo_enfermedad('diagnostico.depresion')");

            Assert.Equal(happy * 3, sad, 6);
            Assert.Equal(happy * 6, longSad, 6);
        }

        [Fact]
        public void MesesTristes_SeGuardanYSeLeen()
        {
            var session = new LifeSession(Content, 3);
            new WeekCycle().AdvanceWeeks(session.World, (20 * GameDate.WeeksPerYear) + 2);
            session.World.Player.SadMonths = 4;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Assert.Equal(4, loaded.World.Player.SadMonths);
        }
    }
}
