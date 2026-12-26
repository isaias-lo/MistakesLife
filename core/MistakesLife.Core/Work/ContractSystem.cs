using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Work
{
    /// <summary>
    /// Fase de sistemas, después de la búsqueda de trabajo y antes de los momentos: decide con qué
    /// contrato entró el jugador a un trabajo nuevo y, al empezar cada mes, si su plazo fijo venció
    /// (ver <see cref="ContractRules"/>). Solo el jugador: la gente del mundo no lleva contrato.
    /// </summary>
    public sealed class ContractSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.contratos";

        private readonly ContentDatabase _content;

        public ContractSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive)
            {
                return;
            }

            ContractRules.Decide(world, _content, player);
            if (context.Date.IsFirstWeekOfMonth)
            {
                ContractRules.CheckEnd(world, _content, player);
            }
        }
    }
}
