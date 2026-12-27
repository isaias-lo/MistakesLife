using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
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
    /// <summary>El celular sobre la escena (D16c): qué muestra sin abrirlo, y cuándo todavía no existe.</summary>
    public class PhoneGlanceTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession AtAge(int years)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (years * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            world.Player.Phone = null;
            world.Player.Mail = null;
            world.Player.Chats = null;
            return session;
        }

        private static LifeSession WithPhone()
        {
            LifeSession session = AtAge(20);
            Run(session.World, "jugador.dar_celular()");
            Run(session.World, "jugador.crear_correo()");
            Run(session.World, "jugador.instalar_app('app.mensajito')");
            session.World.Player.Chats = new ChatInbox(0);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void SinCelularNiCorreo_NoHayNadaQueMostrar()
        {
            Assert.Null(new LifePresenter(AtAge(8)).PhoneGlance());
        }

        [Fact]
        public void ConCorreoPeroSinCelular_SeLeeEnElComputador()
        {
            LifeSession session = AtAge(20);
            Run(session.World, "jugador.crear_correo()");
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");

            PhoneGlanceView glance = new LifePresenter(session).PhoneGlance()!;
            Assert.False(glance.HasPhone);
            Assert.Equal(1, glance.Waiting);
        }

        [Fact]
        public void SinNadaNuevo_NoTraeNumeroNiCara()
        {
            PhoneGlanceView glance = new LifePresenter(WithPhone()).PhoneGlance()!;
            Assert.True(glance.HasPhone);
            Assert.Equal(0, glance.Waiting);
            Assert.Null(glance.WriterId);
        }

        [Fact]
        public void TeEscribenPorMensajito_MuestraLaCaraDeQuienEscribioYSumaElCorreo()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            int mother = world.Player.MotherId!.Value;
            world.Player.Chats!.Receive(mother, world.Date, "chat.madre.llegaste", false);
            Run(world, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            var presenter = new LifePresenter(session);

            PhoneGlanceView glance = presenter.PhoneGlance()!;
            Assert.Equal(mother, glance.WriterId);
            Assert.Equal(2, glance.Waiting);

            presenter.ReadChat(mother);
            glance = presenter.PhoneGlance()!;
            Assert.Null(glance.WriterId);
            Assert.Equal(1, glance.Waiting);
        }
    }
}
