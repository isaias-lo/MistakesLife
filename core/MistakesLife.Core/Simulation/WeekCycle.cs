using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Simulation
{
    /// <summary>
    /// El motor que avanza el mundo de a una semana, corriendo los sistemas
    /// fase por fase y, dentro de cada fase, en el orden en que se registraron.
    /// </summary>
    public sealed class WeekCycle
    {
        private readonly List<IWeeklySystem> _systems = new List<IWeeklySystem>();

        public IReadOnlyList<IWeeklySystem> Systems => _systems;

        public WeekCycle Register(IWeeklySystem system)
        {
            if (system == null)
            {
                throw new ArgumentNullException(nameof(system));
            }

            if (_systems.Any(s => s.Id == system.Id))
            {
                throw new InvalidOperationException($"El sistema {system.Id} ya está registrado.");
            }

            _systems.Add(system);
            return this;
        }

        /// <summary>Simula una semana completa y avanza la fecha.</summary>
        public WeekContext AdvanceWeek(World world) => AdvanceWeek(world, false);

        /// <summary>
        /// Simula una semana completa y avanza la fecha. Con <paramref name="holdMoments"/>, los
        /// momentos del jugador se juntan para el cierre del período (ver <see cref="WeekContext.HoldsMoments"/>).
        /// </summary>
        public WeekContext AdvanceWeek(World world, bool holdMoments)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            // Un flujo de azar por semana, derivado de la semilla y la fecha:
            // la semana N siempre recibe el mismo azar en la misma partida.
            var weekRandom = world.Random.Fork("semana." + world.Date.TotalWeeks);
            var context = new WeekContext(world.Date, weekRandom) { HoldsMoments = holdMoments };

            foreach (WeekPhase phase in Enum.GetValues(typeof(WeekPhase)).Cast<WeekPhase>().OrderBy(p => (int)p))
            {
                foreach (IWeeklySystem system in _systems)
                {
                    if (system.Phase == phase)
                    {
                        system.Tick(world, context);
                    }
                }
            }

            world.AdvanceWeek();
            return context;
        }

        /// <summary>
        /// Avanza hasta <paramref name="maxWeeks"/> semanas, o menos si una semana
        /// pide detener el tiempo, si hay un evento esperando la decisión del jugador
        /// o si el jugador muere. Devuelve las semanas simuladas.
        /// </summary>
        public int AdvanceWeeks(World world, int maxWeeks) => AdvanceWeeks(world, maxWeeks, out _);

        /// <summary>
        /// Igual que <see cref="AdvanceWeeks(World, int)"/>, y además dice si se
        /// detuvo antes de tiempo (evento, día clave o muerte del jugador).
        /// </summary>
        public int AdvanceWeeks(World world, int maxWeeks, out bool stopped) => AdvanceWeeks(world, maxWeeks, false, out stopped);

        /// <summary>
        /// Como <see cref="AdvanceWeeks(World, int, out bool)"/>. Con <paramref name="holdMoments"/> el
        /// período se vive completo: los momentos, los días clave y las cartas esperan al final. Solo lo
        /// corta la muerte del jugador o algo que él agendó y llegó su fecha (pedido de Isaias del 10-12-2026).
        /// </summary>
        public int AdvanceWeeks(World world, int maxWeeks, bool holdMoments, out bool stopped)
        {
            int simulated = 0;
            stopped = false;
            while (simulated < maxWeeks && world.Player.IsAlive)
            {
                WeekContext context = AdvanceWeek(world, holdMoments);
                simulated++;
                if (holdMoments)
                {
                    if (context.EndsPeriod)
                    {
                        stopped = true;
                        break;
                    }

                    continue;
                }

                // Las cartas del mes (decisiones chicas, D15-7) no detienen el tiempo: esperan al
                // cierre del mes, y ahí se para para responderlas.
                bool monthClosedWithCards = world.Cards.Count > 0 && world.Date.IsFirstWeekOfMonth;
                if (context.StopRequested || world.PendingEvents.Count > 0 || monthClosedWithCards)
                {
                    stopped = true;
                    break;
                }
            }

            stopped = stopped || !world.Player.IsAlive;
            return simulated;
        }
    }
}
