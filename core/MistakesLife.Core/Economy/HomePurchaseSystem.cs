using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de personajes (D7b-1b): lo que pasa solo mientras el jugador ve una casa para comprar.
    /// El dueño contesta la oferta la semana que toca (el corredor avisa por Mensajito) y la visita
    /// que no alcanzó a pasar se pierde después de <see cref="HomeVisitRules.MissedWeeks"/> semanas,
    /// como cuando el corredor ya no puede mostrarla. Los bancos contestan la preaprobación del
    /// crédito la semana que toca (D7b-1c), y su correo llega por el diario. Tu familia contesta si
    /// te ayuda con el pie (D7b-1c2), y te escribe por Mensajito.
    /// </summary>
    public sealed class HomePurchaseSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.compra_casa";

        private readonly ContentDatabase _content;

        public HomePurchaseSystem(ContentDatabase content)
        {
            _content = content;
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            HomePurchase? purchase = player.HomePurchase;
            if (!player.IsAlive)
            {
                return;
            }

            // Las llaves, la mudanza y el dividendo (D7b-2a-3).
            HomeKeysRules.Advance(world, _content, player);
            purchase = player.HomePurchase;
            if (purchase == null)
            {
                return;
            }

            if (purchase.Stage == HomePurchaseStage.VisitScheduled && context.Date.WeeksSince(purchase.VisitDate) > HomeVisitRules.MissedWeeks)
            {
                if (purchase.NeighborVisit)
                {
                    // No alcanzó a volver al barrio: la casa sigue vista, como antes de pensar en el vecino.
                    purchase.Stage = HomePurchaseStage.Visited;
                    purchase.NeighborVisit = false;
                    return;
                }

                player.HomePurchase = null;
                return;
            }

            HomeVisitRules.Answer(world, _content, player);
            MortgageRules.Answer(world, _content, player);
            DownPaymentHelpRules.Answer(world, _content, player);
            PartnerLoanRules.Answer(world, _content, player);
            PaperworkRules.Advance(world, _content, player);
        }
    }
}
