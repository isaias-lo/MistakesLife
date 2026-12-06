using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Mercado, parte 3d: "Tu pega". Si trabajas en una empresa de la bolsa, lo que ella informa
    /// llega a tu pega: los malos resultados traen un rumor de recorte (y después la lista) y los
    /// buenos, un bono.
    /// </summary>
    public class StockEmployerTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static StockMarketDefinition Chile => Content.GetCountry("pais.chile").Economy!.StockMarket!;

        /// <summary>Una vida de 30 años que trabaja en una empresa de la bolsa y tiene 100 acciones suyas.</summary>
        private static (LifeSession Session, StockQuote Quote) Worker()
        {
            var session = new LifeSession(Content, 8, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            StockMarket market = StockMarketRules.Ensure(world, Content, "pais.chile")!;
            StockQuote quote = market.Quotes.Values.First(q => q.CompanyId.HasValue && Chile.Instrument(q.InstrumentId)!.IsShare);
            player.Job = new Job(JobKind.Employee, 1500000m, 1) { MonthsInJob = 24, CompanyId = quote.CompanyId };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, 1500000m, new List<PayslipLine>(), 1500000m);
            var scope = new EventScope(world, Content, player, null, readOnly: false);
            Effect.Parse("jugador.marcar('trabajando')").Apply(scope);
            if (player.Account == null)
            {
                Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            }

            player.Money = 3000000m;
            Assert.Equal(StockMarketRules.Refusal.None, StockMarketRules.Buy(world, Content, player, quote.InstrumentId, 100));
            return (session, quote);
        }

        private static Value Eval(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true));

        [Fact]
        public void LaSemanaQueTuEmpresaInformaUnHecho_LoSabeTuPega()
        {
            (LifeSession session, StockQuote quote) = Worker();
            World world = session.World;
            StockMarket market = world.StockMarketOf("pais.chile")!;
            Assert.True(Eval(world, "jugador.empresa_en_bolsa").AsBool("prueba"));
            Assert.Equal(100, Eval(world, "jugador.acciones_tu_empresa").AsNumber("prueba"));
            Assert.Equal(string.Empty, Eval(world, "jugador.hecho_tu_empresa").AsText("prueba"));

            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed, quote.InstrumentId, "bolsa.hecho.resultados_malos", -0.05));
            Assert.Equal("bolsa.hecho.resultados_malos", Eval(world, "jugador.hecho_tu_empresa").AsText("prueba"));

            // El dividendo no cuenta: no cambia nada en tu pega.
            market.AddEvent(new StockMarketEvent(world.Date, market.DaysClosed, quote.InstrumentId, StockMarketRules.DividendEvent, -0.02));
            Assert.Equal("bolsa.hecho.resultados_malos", StockMarketRules.EmployerEventNow(world, world.Player));
        }

        [Fact]
        public void VenderTusAccionesDeLaEmpresa_LasVendeTodas()
        {
            (LifeSession session, StockQuote quote) = Worker();
            World world = session.World;
            Effect.Parse("jugador.vender_acciones_tu_empresa()").Apply(new EventScope(world, Content, world.Player, null, readOnly: false));
            Assert.Null(world.Player.Portfolio!.Holding(quote.InstrumentId));
        }

        [Fact]
        public void SiNoTrabajasEnUnaEmpresaDeLaBolsa_NoHayHechoDeTuEmpresa()
        {
            (LifeSession session, _) = Worker();
            World world = session.World;
            world.Player.Job = new Job(JobKind.Employee, 1500000m, 1);
            Assert.False(Eval(world, "jugador.empresa_en_bolsa").AsBool("prueba"));
            Assert.Null(StockMarketRules.EmployerEventNow(world, world.Player));
        }
    }
}
