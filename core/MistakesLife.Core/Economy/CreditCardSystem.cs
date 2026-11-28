using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas, después de los sueldos y antes de los gastos y las deudas (D6-2c): al
    /// empezar cada mes llega el estado de cuenta de la tarjeta de crédito del jugador y se paga
    /// como él eligió (el total o el mínimo). Ver <see cref="CreditCardRules.Bill"/>.
    /// </summary>
    public sealed class CreditCardSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.tarjeta_credito";

        private readonly ContentDatabase _content;

        public CreditCardSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            if (!context.Date.IsFirstWeekOfMonth || !world.TryGetCharacter(world.PlayerId, out Character? player) || !player.IsAlive)
            {
                return;
            }

            if (player.Account?.Card != null || player.Account?.CardUnbilled > 0)
            {
                CreditCardRules.Bill(world, _content, player);
            }
        }
    }
}
