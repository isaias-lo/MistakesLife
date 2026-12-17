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
    /// Los logos en el mundo 3D (idea 9 de los logos, aprobada por Isaias el 07-12-2026): la escena de tu
    /// casa sabe cuál es tu banco para poner su logo en tus tarjetas.
    /// </summary>
    public class HomeBankLogoTests
    {
        private static LifeSession At24()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (24 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            return session;
        }

        [Fact]
        public void SinCuenta_LaCasaNoTieneBanco_YConCuenta_TieneElTuyo()
        {
            LifeSession session = At24();
            World world = session.World;
            world.Player.Account = null;

            Assert.Null(new LifePresenter(session).Snapshot().Home.BankId);

            world.Player.Money = 100000;
            Effect.Parse("jugador.abrir_cuenta('banco.chile.tapp')").Apply(new EventScope(world, RepoPacks.Content, world.Player, null, readOnly: false));

            Assert.Equal("banco.chile.tapp", new LifePresenter(session).Snapshot().Home.BankId);
        }
    }
}
