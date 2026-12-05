using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La bolsa vive aunque nadie la mire: cada semana se mueven sus cinco días de remate
    /// según la economía del país, a sus empresas les pasan cosas (resultados, huelgas, contratos) que mueven su precio y le llegan por correo a sus accionistas, se cumplen o vencen las órdenes con precio límite, en la semana del dividendo las empresas reparten a sus
    /// accionistas y cada empresa tiene siempre un gerente general (ver <see cref="StockMarketRules"/>).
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
                StockMarketRules.FillOrders(world, market, definition);
                if (context.Date.WeekOfYear == definition.DividendWeek)
                {
                    StockMarketRules.PayDividends(world, market, definition);
                }

                StockMarketRules.EnsureManagers(world, _content, market, definition);
                StockMarketRules.ReportEvents(world, market, context.Date);
            }
        }
    }
}
