using MistakesLife.Core.Characters;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Fase de personajes (D8-1b): la hora médica que no se usó se pierde. Si pasan
    /// <see cref="HealthPlaceRules.MissedWeeks"/> semanas desde el día de la hora y la consulta no
    /// llegó (cada semana pasó otro momento, o ningún momento de consulta calzaba), la hora queda
    /// libre otra vez, como en un consultorio de verdad: no se paga y no queda en la ficha.
    /// </summary>
    public sealed class AppointmentSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.hora_medica";

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (player.Appointment != null && context.Date.WeeksSince(player.Appointment.Date) > HealthPlaceRules.MissedWeeks)
            {
                player.Appointment = null;
            }
        }
    }
}
