using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Night
{
    /// <summary>
    /// Fase de personajes (D8-E2): las noches que el jugador sale según su horario. Cada bloque de la
    /// actividad de salir (<see cref="NightDefinition.Activity"/>) es una noche afuera que se suma a
    /// "Tus noches" y se vuelve con su costumbre, con el riesgo real de esa forma de volver. Con
    /// licencia médica no sale.
    /// </summary>
    public sealed class NightSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.noche";

        private readonly ContentDatabase _content;

        public NightSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            NightDefinition? night = NightRules.Of(_content, player);
            if (night == null || !player.IsAlive || player.Routine == null || Health.SickLeaveRules.OnLeave(player, context.Date))
            {
                return;
            }

            NightRules.RoutineNights(world, _content, player, player.Routine.Count(night.Activity));
        }
    }
}
