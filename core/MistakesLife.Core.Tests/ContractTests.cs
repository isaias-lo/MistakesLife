using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Time;
using MistakesLife.Core.Work;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Paso 1b de "el jugador decide, la máquina no": los contratos a plazo fijo tienen su fecha, te
    /// avisan un mes antes y te renuevan o no según tu desempeño (antes, un dado de 45 % al año para
    /// todos los menores de 25).
    /// </summary>
    public class ContractTests
    {
        private const string Vestuario = "oficio.vendedor.area.vestuario";

        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida de esa edad en Chile que entra recién con contrato a vender ropa.</summary>
        private static LifeSession Hired(int age, ulong seed = 5, string country = "pais.chile")
        {
            var session = new LifeSession(Content, seed, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (age * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dejar_trabajo()");
            Run(world, "jugador.desmarcar('buscando_trabajo')");
            Run(world, "jugador.marcar('trabajando')");
            Run(world, $"jugador.trabajar_en('{Vestuario}')");
            return session;
        }

        private static void Run(World world, string effect) =>
            Scripting.Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static Scripting.Value Eval(World world, string expression) =>
            Scripting.Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: false));

        /// <summary>Reglas de prueba: siempre plazo fijo de 6 meses, y te renuevan con esa probabilidad.</summary>
        private static FixedTermContractsDefinition AlwaysFixed(double renewal) => new FixedTermContractsDefinition
        {
            YoungShare = 1,
            Share = 1,
            Months = new List<int> { 6 },
            MaxRenewals = 1,
            Renewal = new List<RenewalBandDefinition> { new RenewalBandDefinition { Probability = renewal } },
        };

        [Fact]
        public void ContratoNuevo_EnChile_LosJovenesEntranMasAPlazoFijo_YConFechaDeLaLey()
        {
            int youngFixed = 0, adultFixed = 0;
            const int lives = 60;
            for (ulong seed = 1; seed <= lives; seed++)
            {
                LifeSession young = Hired(20, seed);
                ContractRules.Decide(young.World, Content, young.World.Player);
                Job job = young.World.Player.Job!;
                Assert.True(job.ContractSet);
                if (job.IsFixedTerm)
                {
                    youngFixed++;
                    // Un plazo fijo dura como mucho un año (art. 159 N° 4 del Código del Trabajo).
                    Assert.InRange(ContractRules.MonthsLeft(job)!.Value, 1, 12);
                    Assert.Equal("plazo_fijo", Eval(young.World, "jugador.contrato").AsText("prueba"));
                }

                LifeSession adult = Hired(35, seed);
                ContractRules.Decide(adult.World, Content, adult.World.Player);
                if (adult.World.Player.Job!.IsFixedTerm)
                {
                    adultFixed++;
                }
            }

            Assert.InRange(youngFixed, lives / 3, lives - 5);
            Assert.True(adultFixed < youngFixed, $"jóvenes {youngFixed}, adultos {adultFixed}");
            Assert.True(adultFixed > 0);
        }

        [Fact]
        public void ContratoYaDecidido_NoSeVuelveASortear()
        {
            LifeSession session = Hired(30);
            World world = session.World;
            ContractRules.Decide(world, Content, AlwaysFixed(1), world.Player);
            int end = world.Player.Job!.ContractEndMonth!.Value;

            ContractRules.Decide(world, Content, new FixedTermContractsDefinition { Months = new List<int> { 1 } }, world.Player);

            Assert.Equal(end, world.Player.Job!.ContractEndMonth);
        }

        [Fact]
        public void PlazoFijo_AlVencerConRenovacion_LaSegundaRenovacionLoVuelveIndefinido()
        {
            LifeSession session = Hired(22);
            World world = session.World;
            Character player = world.Player;
            FixedTermContractsDefinition rules = AlwaysFixed(1);
            ContractRules.Decide(world, Content, rules, player);
            Job job = player.Job!;

            // Antes de que venza no pasa nada.
            job.MonthsInJob = 5;
            ContractRules.CheckEnd(world, Content, rules, player);
            Assert.False(player.HasFlag(ContractRules.RenewedFlag));

            job.MonthsInJob = 6;
            ContractRules.CheckEnd(world, Content, rules, player);
            Assert.True(player.HasFlag(ContractRules.RenewedFlag));
            Assert.Equal(12, job.ContractEndMonth);
            Assert.Equal(1, job.ContractRenewals);

            job.MonthsInJob = 12;
            ContractRules.CheckEnd(world, Content, rules, player);
            Assert.True(player.HasFlag(ContractRules.PermanentFlag));
            Assert.False(job.IsFixedTerm);
            Assert.Equal("indefinido", Eval(world, "jugador.contrato").AsText("prueba"));
        }

        [Fact]
        public void PlazoFijo_SinRenovacion_ElMomentoTeDejaSinPega_YTuEliges()
        {
            LifeSession session = Hired(22);
            World world = session.World;
            Character player = world.Player;
            FixedTermContractsDefinition rules = AlwaysFixed(0);
            ContractRules.Decide(world, Content, rules, player);
            player.Job!.MonthsInJob = 6;

            ContractRules.CheckEnd(world, Content, rules, player);

            Assert.True(player.HasFlag(ContractRules.NotRenewedFlag));
            Assert.NotNull(player.Job);
            EventDefinition fired = Content.Events.Single(e => e.Id == "evento.pega.fin_plazo_fijo");
            Assert.Equal("consecuencia", fired.BornFrom);
            Assert.True(fired.Options.Count >= 2, "al quedarte sin pega eliges qué hacer");
            Assert.All(fired.Options, o => Assert.Contains("jugador.dejar_trabajo()", o.Effects));
        }

        [Fact]
        public void Renovar_DependeDeTuDesempeno_YDeLaEconomia()
        {
            LifeSession session = Hired(22);
            World world = session.World;
            Character player = world.Player;
            FixedTermContractsDefinition rules = Content.GetCountry("pais.chile").Economy!.Contracts!;
            Job job = player.Job!;

            job.Performance = 30;
            double low = ContractRules.RenewalChance(world, Content, rules, player, job);
            job.Performance = 90;
            double high = ContractRules.RenewalChance(world, Content, rules, player, job);

            Assert.True(high > low * 2, $"bajo {low}, alto {high}");
        }

        [Fact]
        public void AvisoDelMesAntes_EsUnaDecisionDelJugador()
        {
            EventDefinition warning = Content.Events.Single(e => e.Id == "evento.pega.contrato_por_vencer");

            Assert.Contains("meses_para_fin_contrato == 1", warning.Conditions);
            Assert.True(warning.Options.Count >= 2);
            Assert.Contains(warning.Options, o => o.Effects.Any(f => f.Contains("desempeno +=")));
        }

        [Fact]
        public void ElDadoDeFinDeContratoParaTodosLosJovenes_YaNoCorreEnChile()
        {
            EventDefinition old = Content.Events.Single(e => e.Id == "evento.fin_contrato_joven");

            // Queda solo en Argentina, que todavía no tiene su período de prueba (LCT art. 92 bis).
            Assert.Equal("pack.country.argentina", old.PackId);
        }

        [Fact]
        public void SinReglasDeContratos_TodoEsIndefinido_YElMaestroTieneSuFinDeObra()
        {
            LifeSession argentina = Hired(22, country: "pais.argentina");
            ContractRules.Decide(argentina.World, Content, argentina.World.Player);
            Assert.False(argentina.World.Player.Job!.IsFixedTerm);

            Assert.True(Content.GetCareer("oficio.maestro").ContractByWork);
        }

        [Fact]
        public void ElContrato_SeGuardaYSeLee()
        {
            LifeSession session = Hired(22);
            World world = session.World;
            FixedTermContractsDefinition rules = AlwaysFixed(1);
            ContractRules.Decide(world, Content, rules, world.Player);
            world.Player.Job!.MonthsInJob = 6;
            ContractRules.CheckEnd(world, Content, rules, world.Player);
            Job saved = world.Player.Job!;

            Job loaded = LifeSession.Load(Content, session.SaveToText()).World.Player.Job!;

            Assert.True(loaded.ContractSet);
            Assert.Equal(saved.ContractEndMonth, loaded.ContractEndMonth);
            Assert.Equal(1, loaded.ContractRenewals);
        }

        [Fact]
        public void UnTrabajoNuevoSinDecidir_SigueSinDecidirAlGuardar()
        {
            LifeSession session = Hired(22);
            Assert.False(session.World.Player.Job!.ContractSet);

            Job loaded = LifeSession.Load(Content, session.SaveToText()).World.Player.Job!;

            Assert.False(loaded.ContractSet);
        }
    }
}
