using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Fase de decisiones, la primera semana de cada año (P4a): si el jugador cambió su forma de vivir
    /// en Configuración, el cambio rige desde aquí, al cerrar el año (acuerdo con Isaias del 05-12-2026).
    /// </summary>
    public sealed class PaceSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.forma_de_vivir";

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Decisions;

        public void Tick(World world, WeekContext context)
        {
            if (context.Date.WeekOfYear != 1 || !world.NextPace.HasValue)
            {
                return;
            }

            world.Pace = world.NextPace.Value;
            world.NextPace = null;
        }
    }
}
