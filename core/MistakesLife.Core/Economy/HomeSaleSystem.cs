using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La venta de tu casa propia, semana a semana (D7b-3c): unos meses después de publicarla llegan las
    /// ofertas; con trato, la venta avanza paso a paso hasta que te pagan; y, sin venderla, alguna vez alguien
    /// te ofrece comprarla sin que la publiques (idea 9). Ver <see cref="HomeSaleRules"/>.
    /// </summary>
    public sealed class HomeSaleSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.venta_casa";

        private readonly ContentDatabase _content;

        public HomeSaleSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || player.Home == null)
            {
                return;
            }

            HomeSale? sale = player.Home.Sale;
            if (sale == null)
            {
                if (context.Date.IsFirstWeekOfMonth)
                {
                    HomeSaleRules.MaybeUnsolicited(world, _content, player);
                }

                return;
            }

            if (sale.HasBuyer)
            {
                HomeSaleRules.Advance(world, _content, player);
                return;
            }

            if (sale.ListedWeek is int listed && context.Date.TotalWeeks - listed >= HomeSaleRules.OfferWeeks(_content, player))
            {
                HomeSaleRules.ReceiveOffers(world, _content, player);
            }
        }
    }
}
