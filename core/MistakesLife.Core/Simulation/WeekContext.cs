using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Simulation
{
    /// <summary>
    /// Datos de la semana que se está simulando, compartidos por todos los sistemas.
    /// </summary>
    public sealed class WeekContext
    {
        private readonly GameRandom _weekRandom;

        internal WeekContext(GameDate date, GameRandom weekRandom)
        {
            Date = date;
            _weekRandom = weekRandom;
        }

        /// <summary>Fecha de la semana que se simula.</summary>
        public GameDate Date { get; }

        /// <summary>
        /// Si los momentos del jugador se juntan hasta el final del período (la semana, el mes o el
        /// año que pidió avanzar): un momento no detiene el tiempo ni impide que lleguen otros; esperan
        /// todos juntos al cierre (pedido de Isaias del 10-12-2026).
        /// </summary>
        public bool HoldsMoments { get; internal set; }

        /// <summary>
        /// Si esta semana llegó algo con fecha que el jugador agendó (la hora médica, la visita a una
        /// casa, la entrevista en la oficina, la cita): aun juntando momentos, el período termina aquí,
        /// porque eso se vive en su fecha.
        /// </summary>
        public bool EndsPeriod { get; private set; }

        /// <summary>Termina el período al cerrar esta semana (ver <see cref="EndsPeriod"/>).</summary>
        public void EndPeriod() => EndsPeriod = true;

        /// <summary>
        /// Si algún sistema la activa, el tiempo se detiene al terminar esta semana
        /// (un "día clave" que el jugador debe vivir con calma).
        /// </summary>
        public bool StopRequested { get; private set; }

        /// <summary>Motivo de la detención (clave de texto), si la hay.</summary>
        public string? StopReason { get; private set; }

        public void RequestStop(string reasonKey)
        {
            if (StopRequested)
            {
                return;
            }

            StopRequested = true;
            StopReason = reasonKey;
        }

        /// <summary>
        /// Azar propio de un sistema para esta semana. Cada sistema recibe su
        /// propio flujo, así que lo que haga uno no altera el azar de otro.
        /// </summary>
        public GameRandom RandomFor(string systemId) => _weekRandom.Fork(systemId);
    }
}
