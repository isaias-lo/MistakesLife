using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class DiversityEventsTests
    {
        /// <summary>Juega con los paquetes reales hasta la edad pedida, eligiendo siempre la primera opción.</summary>
        private static LifeSession Play(Action<Character> setUp, int years, ulong seed = 11)
        {
            var session = new LifeSession(RepoPacks.Content, seed);
            setUp(session.World.Player);
            int target = years * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                    continue;
                }

                session.Advance(target - session.World.Player.AgeInWeeks(session.World.Date));
            }

            return session;
        }

        private static bool Saw(LifeSession session, string eventId) =>
            session.World.EventHistory.Any(h => h.EventId == eventId);

        private static Gender Other(Gender gender) => gender == Gender.Female ? Gender.Male : Gender.Female;

        [Fact]
        public void PersonaTransEnChile_SeDescubre_ViveSuIdentidad_YCambiaSuRegistroConLaLey()
        {
            Gender felt = Gender.Female;
            string name = string.Empty;
            // Hasta los 50: el cambio registral llega con la ley.
            LifeSession session = Play(p => { felt = Other(p.Gender); p.GenderIdentity = felt; name = p.FirstName; }, 50);
            Character player = session.World.Player;

            Assert.True(player.HasFlag("siente_identidad"));
            Assert.True(player.HasFlag("vive_identidad"));
            Assert.Equal(felt, player.Gender);
            Assert.NotEqual(name, player.FirstName);
            Assert.Contains(session.World.Journal, e => e.CharacterId == player.Id && e.TextKey == "diario.cambio_registral");
            // Contarlo depende de un 15 % al año: no se exige que haya pasado, sino que vivir tu
            // identidad deje abierto salir del clóset (ya pasó, o todavía puede pasar).
            EventDefinition comingOut = session.Content.Events.Single(e => e.Id == "evento.salir_del_closet");
            Assert.True(player.HasFlag("fuera_del_closet")
                || Expression.Parse(comingOut.Conditions!).IsTrue(new EventScope(session.World, session.Content, player, null, readOnly: true)));
        }

        [Fact]
        public void PersonaTransEnChile_NoCambiaSuRegistroAntesDeLaEdadDeLaLey()
        {
            LifeSession session = Play(p => p.GenderIdentity = Other(p.Gender), 13);

            Assert.False(Saw(session, "evento.cambio_registral"));
        }

        [Fact]
        public void PersonaNoBinariaEnChile_NoPuedeCambiarSuRegistro_PorqueLaLeyNoLoPermite()
        {
            // Vivir tu identidad depende de un 20 % al año: se busca una vida donde haya pasado
            // (la prueba no depende de una sola semilla).
            Gender registered = Gender.Female;
            LifeSession? session = null;
            for (ulong seed = 11; seed < 31 && (session == null || !session.World.Player.HasFlag("vive_identidad")); seed++)
                session = Play(p => { registered = p.Gender; p.GenderIdentity = Gender.NonBinary; }, 30, seed);

            Assert.True(session!.World.Player.HasFlag("vive_identidad"));
            Assert.False(Saw(session, "evento.cambio_registral"));
            Assert.Equal(registered, session.World.Player.Gender);
        }

        [Fact]
        public void PersonaGayOLesbiana_DescubreSuAtraccion_SaleDelCloset_YSuFamiliaReacciona()
        {
            // Salir del clóset depende de cada vida (no todos lo hacen): de 5 vidas, en casi
            // todas pasa. Se revisa la cadena completa en las que pasa, y que pase en la mayoría.
            int out_ = 0;
            for (ulong seed = 11; seed < 16; seed++)
            {
                LifeSession session = Play(p => p.Orientation = Orientation.Homosexual, 45, seed);
                Character player = session.World.Player;
                if (!player.IsAlive)
                {
                    continue;
                }

                // Descubrirlo es del azar de cada vida (35 % al año de los 12 a los 25): en unas
                // 60 vidas medidas pasó en todas, pero no es seguro. Sin descubrirlo no sale del clóset.
                if (!Saw(session, "evento.descubrir_atraccion"))
                {
                    Assert.False(player.HasFlag("fuera_del_closet"));
                    continue;
                }

                if (player.HasFlag("fuera_del_closet"))
                {
                    out_++;
                    Assert.True(Saw(session, "evento.familia_apoya") || Saw(session, "evento.familia_le_cuesta"));
                }
            }

            Assert.True(out_ >= 3, $"Solo {out_} de 5 vidas salieron del clóset.");
        }

        [Fact]
        public void PersonaHeterosexualYCis_NoVeEventosDeDescubrirse()
        {
            LifeSession session = Play(p => { p.Orientation = Orientation.Heterosexual; p.GenderIdentity = p.Gender; }, 25);

            Assert.False(Saw(session, "evento.descubrir_atraccion"));
            Assert.False(Saw(session, "evento.identidad_ninez"));
            Assert.False(Saw(session, "evento.salir_del_closet"));
        }

        [Fact]
        public void Lenguaje_CambiarGeneroYNombre_SoloEnEfectos()
        {
            var session = new LifeSession(RepoPacks.Content, 5);
            session.Advance(20 * GameDate.WeeksPerYear);
            Character player = session.World.Player;
            string name = player.FirstName;
            string other = player.Gender == Gender.Female ? "masculino" : "femenino";
            var scope = new EventScope(session.World, session.Content, player, null, readOnly: false);

            Effect.Parse($"jugador.cambiar_genero('{other}')").Apply(scope);
            Effect.Parse("jugador.cambiar_nombre()").Apply(scope);

            Assert.NotEqual(name, player.FirstName);
            Assert.True(Expression.Parse($"jugador.genero == '{other}' && jugador.sexo != jugador.genero").IsTrue(new EventScope(session.World, session.Content, player, null, readOnly: true)));
            Assert.Throws<ScriptException>(() => Effect.Parse("jugador.cambiar_genero('otro')").Apply(scope));
            Assert.Throws<ScriptException>(() => Expression.Parse("jugador.cambiar_nombre() == nada").IsTrue(new EventScope(session.World, session.Content, player, null, readOnly: true)));
        }
    }
}
