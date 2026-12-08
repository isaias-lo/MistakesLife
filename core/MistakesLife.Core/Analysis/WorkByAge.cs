using System;

namespace MistakesLife.Core.Analysis
{
    /// <summary>
    /// Trabajo por edad en el simulador: en cada cumpleaños de cada vida se anota si la
    /// persona sigue viva, si trabaja (y si es informal) y si está buscando trabajo.
    /// Sirve para comparar el juego con las encuestas, que miden por tramos de edad
    /// (por ejemplo "de 65 a 69 años" o "70 y más"), sumando todos los años de un tramo
    /// en vez de mirar una sola edad al final (que depende mucho del azar).
    /// </summary>
    public sealed class WorkByAge
    {
        /// <summary>Edad más alta que se anota.</summary>
        public const int MaxAge = 110;

        private readonly int[] _alive = new int[MaxAge + 1];
        private readonly int[] _working = new int[MaxAge + 1];
        private readonly int[] _informal = new int[MaxAge + 1];
        private readonly int[] _searching = new int[MaxAge + 1];
        private readonly int[] _aliveWomen = new int[MaxAge + 1];
        private readonly int[] _workingWomen = new int[MaxAge + 1];

        /// <summary>Anota a una persona viva en su cumpleaños número <paramref name="age"/>.</summary>
        internal void Record(int age, bool working, bool informal, bool searching, bool woman = false)
        {
            if (age < 0 || age > MaxAge)
            {
                return;
            }

            _alive[age]++;
            if (woman)
            {
                _aliveWomen[age]++;
            }

            if (working)
            {
                _working[age]++;
                if (woman)
                {
                    _workingWomen[age]++;
                }

                if (informal)
                {
                    _informal[age]++;
                }
            }
            else if (searching)
            {
                _searching[age]++;
            }
        }

        /// <summary>Suma lo anotado en otra tabla (para juntar las vidas).</summary>
        internal void Add(WorkByAge other)
        {
            for (int age = 0; age <= MaxAge; age++)
            {
                _alive[age] += other._alive[age];
                _working[age] += other._working[age];
                _informal[age] += other._informal[age];
                _searching[age] += other._searching[age];
                _aliveWomen[age] += other._aliveWomen[age];
                _workingWomen[age] += other._workingWomen[age];
            }
        }

        /// <summary>Años vividos en el tramo (una persona de 66 a 68 cuenta 3).</summary>
        public int Alive(int from, int to) => Sum(_alive, from, to);

        /// <summary>Tasa de ocupación del tramo: años trabajando sobre años vividos, en %.</summary>
        public double PercentWorking(int from, int to) => Percent(Sum(_working, from, to), Alive(from, to));

        /// <summary>Tasa de ocupación de las mujeres del tramo, en %.</summary>
        public double PercentWorkingWomen(int from, int to) => Percent(Sum(_workingWomen, from, to), Sum(_aliveWomen, from, to));

        /// <summary>Tasa de ocupación de los hombres del tramo, en %.</summary>
        public double PercentWorkingMen(int from, int to) =>
            Percent(Sum(_working, from, to) - Sum(_workingWomen, from, to), Alive(from, to) - Sum(_aliveWomen, from, to));

        /// <summary>De los que trabajan en el tramo, cuántos sin contrato, en %.</summary>
        public double PercentInformalOfWorkers(int from, int to) => Percent(Sum(_informal, from, to), Sum(_working, from, to));

        /// <summary>Tasa de desocupación del tramo: buscan / (trabajan + buscan), en %.</summary>
        public double PercentUnemployed(int from, int to)
        {
            int searching = Sum(_searching, from, to);
            return Percent(searching, Sum(_working, from, to) + searching);
        }

        private static int Sum(int[] values, int from, int to)
        {
            int total = 0;
            for (int age = Math.Max(0, from); age <= Math.Min(MaxAge, to); age++)
            {
                total += values[age];
            }

            return total;
        }

        private static double Percent(int part, int whole) => whole == 0 ? 0 : 100.0 * part / whole;
    }
}
