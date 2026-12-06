using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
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

                if (context.Date.IsFirstWeekOfMonth)
                {
                    HomeRentalRules.CollectMonth(world, _content, player, context.Date);
                }

                return;
            }

            if (rental.ListedWeek is int listed && context.Date.TotalWeeks - listed >= HomeRentalRules.ApplicantWeeks(_content, player))
            {
                rental.ListedWeek = null;
                rental.ApplicantIds.Clear();
                int count = HomeRentalRules.ApplicantCount(_content, player);
                for (int i = 0; i < count; i++)
                {
                    rental.ApplicantIds.Add(FamilyFactory.CreateTenantApplicant(world, _content, player, i).Id);
                }

                if (count > 0)
                {
                    world.WriteJournal(player.Id, HomeRentalRules.ApplicantsJournal);
                }
            }
        }
    }
}
