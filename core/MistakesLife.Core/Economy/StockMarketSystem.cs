using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La bolsa vive aunque nadie la mire: cada semana se mueven sus cinco días de remate
    /// según la economía del país, a sus empresas les pasan cosas (resultados, huelgas, contratos) que mueven su precio y le llegan por correo a sus accionistas, se cumplen o vencen las órdenes con precio límite, en la semana del dividendo las empresas reparten a sus
    /// accionistas (antes, en abril, hacen su junta: ver <see cref="StockMeetingRules"/>) y cada empresa tiene siempre un gerente general (ver <see cref="StockMarketRules"/>).
    /// Los hechos se deciden una semana antes, y tu gente te puede contar uno (o pasarte un
    /// rumor); si usas un dato de adentro, la CMF te puede multar (ver <see cref="StockTipRules"/>).
    /// </summary>
    public sealed class StockMarketSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.bolsa";

        private readonly ContentDatabase _content;

        public StockMarketSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            foreach (CountryDefinition country in _content.Countries.Where(c => c.Economy?.StockMarket != null).OrderBy(c => c.Id, System.StringComparer.Ordinal))
            {
                CountryEconomy? economy = world.EconomyOf(country.Id);
                if (economy == null)
                {
                    continue;
                }

                StockMarketDefinition definition = country.Economy!.StockMarket!;
                StockMarket market = StockMarketRules.Ensure(world, _content, country.Id)!;
                StockMarketRules.SimulateWeek(market, definition, economy.PhaseId, economy.AnnualInflation, world.Random.Fork("bolsa.semana." + country.Id + "." + context.Date.TotalWeeks), context.Date);
                StockMarketRules.FillOrders(world, _content, market, definition);
                StockMeetingRules.Hold(world, market, definition, context.Date, world.Random.Fork("bolsa.junta." + country.Id + "." + context.Date.TotalWeeks));
                StockMeetingRules.Call(world, _content, market, definition, context.Date);
                if (context.Date.WeekOfYear == definition.DividendWeek)
                {
                    StockMarketRules.PayDividends(world, market, definition);
                }

                ManagerSuccessionRules.Week(world, _content, market, definition);
                StockMarketRules.EnsureManagers(world, _content, market, definition);
                StockMarketRules.ReportEvents(world, market, context.Date);
                StockTipRules.CheckTrades(world, market, definition, context.Date, world.Random.Fork("bolsa.cmf." + country.Id + "." + context.Date.TotalWeeks));
                StockTipRules.FollowCases(world, market, definition, context.Date);
                StockTipRules.TellTips(world, _content, market, definition, context.Date, world.Random.Fork("bolsa.datos." + country.Id + "." + context.Date.TotalWeeks));
            }
        }
    }
}
