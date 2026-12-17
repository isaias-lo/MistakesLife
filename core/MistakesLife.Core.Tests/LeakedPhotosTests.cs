using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Después del robo, parte 2 (D8-E2d-3b, ideas 69, 71 y 68 aprobadas por Isaias el 14-12-2026): si tu
    /// celular no tenía clave, te avisan que entraron a tu Instante; si no cambias la clave, aparece una
    /// cuenta falsa con tus fotos y, si no haces nada, corre el rumor en la pega.
    /// </summary>
    public class LeakedPhotosTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        /// <summary>Una persona de 30 años en Chile con celular sin clave e Instante.</summary>
        private static LifeSession Adult()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            Settle(session);
            World world = session.World;
            world.Player.Routine = new Routine("libre");
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.instalar_app('app.instante')");
            world.Player.ClearFlag(FraudRules.LockFlag);
            return session;
        }

        private static void Settle(LifeSession session)
        {
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }
        }

        /// <summary>Planta la semilla con toda su fuerza y espera su momento (contestando lo demás con la primera opción).</summary>
        private static PendingEvent? Wake(LifeSession session, string seedId, string eventId)
        {
            Run(session.World, "plantar('" + seedId + "')");
            Run(session.World, "semilla('" + seedId + "').fuerza = 100");
            for (int week = 0; week < 40; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending)
                {
                    if (pending.EventId == eventId)
                    {
                        return pending;
                    }

                    session.Choose(pending.AvailableOptions[0]);
                }
            }

            return null;
        }

        [Fact]
        public void SinClave_TeAvisanQueEntraronATuInstante()
        {
            LifeSession session = Adult();
            PendingEvent? login = Wake(session, "semilla.chile.noche.cuenta_entrada", "evento.chile.noche.inicio_sesion");

            Assert.NotNull(login);
            Assert.Equal("app.instante", new LifePresenter(session).MomentCard()!.AppId);
        }

        [Fact]
        public void ConClave_NoLlegaElAviso()
        {
            LifeSession session = Adult();
            session.World.Player.SetFlag(FraudRules.LockFlag);

            Assert.Null(Wake(session, "semilla.chile.noche.cuenta_entrada", "evento.chile.noche.inicio_sesion"));
        }

        [Fact]
        public void NoCambiarLaClave_DejaLasFotosFiltradasParaDespues()
        {
            EventDefinition login = Content.GetEvent("evento.chile.noche.inicio_sesion");
            Assert.Contains(login.Options, o => o.Effects.Contains("plantar('semilla.chile.noche.fotos_filtradas')"));
            Assert.Contains(login.Options, o => !o.Effects.Any(e => e.StartsWith("plantar(")));
        }

        [Fact]
        public void LasFotosFiltradas_SalenEnInstante_YNoHacerNada_LlevaElRumorALaPega()
        {
            LifeSession session = Adult();
            PendingEvent? leak = Wake(session, "semilla.chile.noche.fotos_filtradas", "evento.chile.noche.fotos_filtradas");

            Assert.NotNull(leak);
            EventDefinition definition = Content.GetEvent(leak!.EventId);
            Assert.Contains(definition.Options, o => o.Effects.Contains("plantar('semilla.chile.noche.rumor_pega')"));
            Assert.Contains(definition.Options, o => o.Effects.Contains("jugador.denunciar('denuncia.suplantacion')"));
        }

        [Fact]
        public void ElRumor_LeBajaElRespetoATusColegas()
        {
            LifeSession session = Adult();
            World world = session.World;
            Run(world, "jugador.trabajar(sueldo_minimo(), 'dependiente')");
            Settle(session);
            session.Advance(1);
            Settle(session);
            var colleagues = Devices.ChatSystem.PeopleAs(world, world.Player, "colega", 0).ToList();
            var before = colleagues.ToDictionary(c => c.Id, c => RelationshipRules.Feelings(world, c, world.Player).Respect);

            Run(world, "jugador.rumor_en_la_pega()");

            foreach (Character colleague in colleagues)
            {
                Assert.True(RelationshipRules.Feelings(world, colleague, world.Player).Respect <= before[colleague.Id]);
            }
        }

        [Fact]
        public void ElRobo_DiceDondeSeVioTuCelular()
        {
            LifeSession session = Adult();
            session.World.Player.NightStep = NightRules.Theft;
            NightCardView? theft = null;
            for (int week = 0; week < 3 && theft == null; week++)
            {
                session.Advance(1);
                while (session.Pending is PendingEvent pending && theft == null)
                {
                    if (pending.EventId == "evento.chile.noche.hurto")
                    {
                        theft = new LifePresenter(session).NightCard();
                    }
                    else
                    {
                        session.Choose(pending.AvailableOptions[0]);
                    }
                }
            }

            Assert.NotNull(theft);
            Assert.Contains(theft!.TheftNotes, n => n.StartsWith("Dónde está tu celular"));
        }
    }
}
