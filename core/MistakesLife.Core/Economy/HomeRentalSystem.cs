using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El arriendo de tu casa propia, semana a semana (D7b-3b): unas semanas después de publicarla te
    /// escriben los postulantes; la primera semana de cada mes tu arrendatario te paga (con el reajuste
    /// del contrato); y cuando se cumple el aviso que le diste, se va y le devuelves la garantía. Ver
    /// <see cref="HomeRentalRules"/>.
    /// </summary>
    public sealed class HomeRentalSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.arriendo_casa";

        private readonly ContentDatabase _content;

        public HomeRentalSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            HomeRental? rental = player.Home?.Rental;
            if (!player.IsAlive || rental == null)
            {
                return;
            }

            if (rental.TenantId != null)
            {
                Character? tenant = HomeRentalRules.Tenant(world, player);
                if (tenant == null || !tenant.IsAlive || (rental.EndsOn is Time.GameDate ends && context.Date >= ends))
                {
                    HomeRentalRules.End(world, player);
                    return;
                }

                if (RentTroubleRules.EvictionDue(player, context.Date))
                {
                    RentTroubleRules.Evict(world, player);
                    return;
                }

                if (context.Date.IsFirstWeekOfMonth)
                {
                    HomeRentalRules.CollectMonth(world, _content, player, context.Date);
                }

                return;
            }

            if (rental.ListedWeek is int listed && context.Date.TotalWeeks - listed >= HomeRentalRules.ApplicantWeeks(_content, player))
            {
                HomeRentalRules.ReceiveApplicants(world, _content, player);
            }
        }
    }
}
