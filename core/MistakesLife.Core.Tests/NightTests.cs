using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Night;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La noche (D8-E2, aprobada por Isaias el 06-12-2026): salir con el grupo, elegir cómo vuelves
    /// (cada forma con su precio y su riesgo real), lo que puede pasar de vuelta y la denuncia, que
    /// queda abierta para el módulo de justicia. Tu auto solo aparece si tienes uno.
    /// </summary>
    public class NightTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static NightDefinition Chile => Content.GetCountry("pais.chile").Night!;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static bool Check(World world, string condition) =>
            Expression.Parse(condition).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool(condition);

        /// <summary>Una persona de 25 años en Chile, con celular, sin momentos pendientes ni horario.</summary>
        private static LifeSession Adult(ulong seed = 3)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (25 * GameDate.WeeksPerYear) + 2);
            while (session.Pending is PendingEvent pending)
            {
                session.Choose(pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            player.Routine = new Routine("libre");
            Run(session.World, "jugador.dar_celular()");
            player.Move(session.World.Date, "movimiento.prueba", 500000);
            return session;
        }

        /// <summary>Avanza hasta que aparece ese momento (eligiendo lo primero en los demás), o null.</summary>
        private static PendingEvent? WaitFor(LifeSession session, string eventId, int weeks = 4)
        {
            for (int i = 0; i < weeks; i++)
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

        private static void ChooseText(LifeSession session, string eventId, string optionKey)
        {
            Content.TryGetEvent(eventId, out EventDefinition? ev);
            session.Choose(ev!.Options.FindIndex(o => o.TextKey == optionKey));
        }

        [Fact]
        public void Chile_TieneSuNoche_YCaminarEsMasRiesgosoQueElCabify()
        {
            NightRideDefinition cabify = Chile.Ride("vuelta.cabify")!;
            NightRideDefinition walk = Chile.Ride("vuelta.caminar")!;
            NightRideDefinition stay = Chile.Ride("vuelta.quedarse")!;

            Assert.True(cabify.Price > Chile.Ride("vuelta.micro_nocturna")!.Price);
            Assert.True(walk.Risks["hurto"] > cabify.Risks["hurto"]);
            Assert.True(walk.Risks["asalto"] > cabify.Risks["asalto"]);
            Assert.Empty(stay.Risks);
            Assert.Equal("tiene_auto", Chile.Ride("vuelta.auto")!.RequiredFlag);
            Assert.Null(Chile.Ride(Chile.DefaultRide)!.RequiredFlag);
        }

        [Fact]
        public void SalirHastaQueCierran_SumaLaNoche_YDejaPendienteElMomentoDeLaVuelta()
        {
            LifeSession session = Adult();
            World world = session.World;

            Run(world, "jugador.salir_de_noche('tarde')");

            Assert.Equal(NightRules.RideStep, world.Player.NightStep);
            Assert.Equal(1, NightRules.NightsInMonth(world.Player, world.Date));
            Assert.True(Check(world, "jugador.noches_del_mes == 1 && jugador.noche_paso == 'vuelta'"));

            PendingEvent? moment = WaitFor(session, "evento.chile.noche.vuelta");
            Assert.NotNull(moment);
        }

        [Fact]
        public void IrUnRato_SumaLaNoche_SinMomentoDeVuelta()
        {
            LifeSession session = Adult();
            Run(session.World, "jugador.salir_de_noche('temprano')");

            Assert.Equal(string.Empty, session.World.Player.NightStep);
            Assert.Equal(1, NightRules.NightsInMonth(session.World.Player, session.World.Date));
        }

        [Fact]
        public void VolverEnCabify_LoCobraAPreciosDeHoy_YQuedaComoTuCostumbre()
        {
            LifeSession session = Adult();
            World world = session.World;
            Character player = world.Player;
            Run(world, "jugador.salir_de_noche('tarde')");
            decimal before = player.Money;
            decimal price = NightRules.PriceToday(world, player, Chile.Ride("vuelta.cabify")!);

            Run(world, "jugador.volver_de_noche('vuelta.cabify')");

            Assert.True(price > 0);
            Assert.Equal(before - price, player.Money);
            Assert.Equal("vuelta.cabify", player.NightRide);
            Assert.Equal("vuelta.cabify", NightRules.Habit(Chile, player)!.Id);
        }

        [Fact]
        public void QuedarseDondeUnAmigo_NuncaTermina_EnRoboNiCaida()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LifeSession session = Adult(seed);
                Run(session.World, "jugador.salir_de_noche('tarde')");
                Run(session.World, "jugador.volver_de_noche('vuelta.quedarse')");

                // Llega bien: a lo más queda la foto de la noche por subir (D8-E2d-2).
                Assert.Contains(session.World.Player.NightStep, new[] { string.Empty, NightRules.PhotoStep });
            }
        }

        [Fact]
        public void TuAuto_SoloSePuedeElegir_SiTienesAuto()
        {
            LifeSession session = Adult();
            World world = session.World;

            Assert.False(Check(world, "jugador.puede_volver('vuelta.auto')"));
            Assert.Throws<ScriptException>(() => Run(world, "jugador.volver_de_noche('vuelta.auto')"));

            // El módulo de autos (que viene) pone esta marca al comprar uno.
            Run(world, "jugador.marcar('tiene_auto')");

            Assert.True(Check(world, "jugador.puede_volver('vuelta.auto')"));
        }

        [Fact]
        public void ElAzarDeLaNoche_DevuelveLoQuePasa_SegunElRiesgoDeLaVuelta()
        {
            var sure = new NightRideDefinition { Id = "vuelta.prueba", Risks = new Dictionary<string, double> { ["hurto"] = 1 } };
            var safe = new NightRideDefinition { Id = "vuelta.prueba2" };
            var random = new GameRandom(7);

            Assert.Equal(NightRules.Theft, NightRules.Roll(random, sure, 1));
            Assert.Equal(string.Empty, NightRules.Roll(random, safe, 1));
        }

        [Fact]
        public void TeRobanElCelular_LoPierdes_YLaDenunciaQuedaAnotadaParaLaJusticia()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.NightStep = NightRules.Theft;

            PendingEvent? moment = WaitFor(session, "evento.chile.noche.hurto");
            Assert.NotNull(moment);
            Assert.Null(player.Phone);

            ChooseText(session, "evento.chile.noche.hurto", "opcion.chile.noche.hurto.todo");

            // Después del robo puede seguir el fraude (si entraron a sus apps); si no, la noche terminó.
            Assert.Contains(player.NightStep, new[] { string.Empty, FraudRules.FraudStep });
            PoliceReport report = Assert.Single(player.PoliceReports);
            Assert.Equal("denuncia.robo_celular", report.Kind);
            Assert.True(report.Filed);
            Assert.True(player.HasFlag("bloqueo_a_tiempo"));
        }

        [Fact]
        public void SiLoDejasParaDespues_LaDenunciaQuedaComoNoPuesta()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.NightStep = NightRules.Theft;

            Assert.NotNull(WaitFor(session, "evento.chile.noche.hurto"));
            ChooseText(session, "evento.chile.noche.hurto", "opcion.chile.noche.hurto.despues");

            Assert.False(Assert.Single(player.PoliceReports).Filed);
            Assert.False(player.HasFlag("bloqueo_a_tiempo"));
        }

        [Fact]
        public void LasNochesDeTuHorario_SeSumanATusNoches()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            player.Routine!.Set(4, RoutineBlock.Night, "actividad.carrete");
            player.Routine.Set(5, RoutineBlock.Night, "actividad.carrete");

            int before = NightRules.LastMonths(player, session.World.Date, 2).Sum();
            WaitFor(session, "evento.nunca", weeks: 4);

            Assert.True(NightRules.LastMonths(player, session.World.Date, 2).Sum() >= before + 8);
        }

        [Fact]
        public void LaNoche_SeGuarda_YSeLeeIgual()
        {
            LifeSession session = Adult();
            World world = session.World;
            Run(world, "jugador.salir_de_noche('tarde')");
            Run(world, "jugador.denunciar('denuncia.asalto')");
            world.Player.NightRide = "vuelta.caminar";

            World again = LifeSession.LoadFromBytes(Content, session.SaveToBytes()).World;

            Character player = again.Player;
            Assert.Equal(NightRules.RideStep, player.NightStep);
            Assert.Equal("vuelta.caminar", player.NightRide);
            Assert.Equal(1, NightRules.NightsInMonth(player, again.Date));
            Assert.Equal("denuncia.asalto", Assert.Single(player.PoliceReports).Kind);
        }

        [Fact]
        public void LaMedica_VeComoCausaDelInsomnio_SalirMuchoDeNoche()
        {
            LifeSession session = Adult();
            World world = session.World;
            double calm = Health.MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.insomnio");

            NightRules.AddNights(world.Player, world.Date, 9);

            Assert.True(Health.MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.insomnio") > calm);
        }
    }
}
