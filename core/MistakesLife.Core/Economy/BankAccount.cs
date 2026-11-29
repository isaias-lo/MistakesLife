using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La cuenta del jugador en un banco de su país. Guarda la cartola de los últimos dos
    /// años: cada entrada y salida de plata con su fecha y su causa.
    /// </summary>
    public sealed class BankAccount
    {
        /// <summary>Cuántas semanas de cartola se guardan (dos años).</summary>
        public const int KeptWeeks = 2 * GameDate.WeeksPerYear;

        private readonly List<BankMovement> _movements = new List<BankMovement>();

        public BankAccount(string bankId, GameDate opened)
        {
            BankId = bankId;
            Opened = opened;
        }

        /// <summary>El banco (id de economia.bancos).</summary>
        public string BankId { get; }

        /// <summary>Cuándo se abrió.</summary>
        public GameDate Opened { get; }

        /// <summary>La cartola, de la más antigua a la más nueva.</summary>
        public IReadOnlyList<BankMovement> Movements => _movements;

        /// <summary>Cuántos puntajes de meses pasados se guardan (para decir cuánto tenías hace un año).</summary>
        public const int ScoreMonthsKept = 13;

        private readonly List<int> _scoreHistory = new List<int>();

        /// <summary>Tu puntaje en el banco, de 1 a 999 (D6-2a). 0 si el país no tiene puntaje.</summary>
        public int CreditScore { get; internal set; }

        /// <summary>Cuántos meses seguidos llevas pagando todo a tiempo.</summary>
        public int MonthsOnTime { get; internal set; }

        /// <summary>El puntaje de cada mes, del más viejo al más nuevo (hasta <see cref="ScoreMonthsKept"/>).</summary>
        public IReadOnlyList<int> ScoreHistory => _scoreHistory;

        /// <summary>Anota el puntaje del mes (y olvida los de hace más de un año).</summary>
        internal void RecordScore(int score)
        {
            CreditScore = score;
            _scoreHistory.Add(score);
            if (_scoreHistory.Count > ScoreMonthsKept)
            {
                _scoreHistory.RemoveAt(0);
            }
        }

        /// <summary>Tu tarjeta de crédito (id de economia.bancos.tarjetas), o null si no tienes. D6-2c.</summary>
        public string? Card { get; internal set; }

        /// <summary>El cupo de tu tarjeta, en dinero del día en que te la dieron.</summary>
        public decimal CardLimit { get; internal set; }

        private readonly HashSet<string> _cardExpenses = new HashSet<string>();
        private readonly List<BankMovement> _cardMovements = new List<BankMovement>();

        /// <summary>
        /// Los gastos del mes que pagas con la tarjeta (claves de "economia.bancos.tarjetas.gastos":
        /// el id del servicio, "supermercado" o "plan_salud"). Los eliges tú.
        /// </summary>
        public IReadOnlyCollection<string> CardExpenses => _cardExpenses;

        /// <summary>Si cada mes pagas el total de la tarjeta (true) o solo el mínimo (false). Lo eliges tú.</summary>
        public bool CardPaysFull { get; internal set; } = true;

        /// <summary>Lo que llevas cargado a la tarjeta este mes: se factura al empezar el mes que viene.</summary>
        public decimal CardUnbilled { get; internal set; }

        /// <summary>El último estado de cuenta: lo facturado (lo de ese mes más lo que ya debías en la tarjeta).</summary>
        public decimal CardStatement { get; internal set; }

        /// <summary>Lo que pagaste del último estado de cuenta, en el momento (el total, o 0 si quedó para el mínimo).</summary>
        public decimal CardStatementPaid { get; internal set; }

        /// <summary>Lo que cargaste a la tarjeta, del más antiguo al más nuevo (dos años, como la cartola).</summary>
        public IReadOnlyList<BankMovement> CardMovements => _cardMovements;

        /// <summary>Elige si ese gasto del mes se paga con la tarjeta.</summary>
        internal void SetCardExpense(string key, bool onCard)
        {
            if (onCard)
            {
                _cardExpenses.Add(key);
            }
            else
            {
                _cardExpenses.Remove(key);
            }
        }

        /// <summary>Anota una compra con la tarjeta y borra las de hace más de dos años.</summary>
        internal void AddCardMovement(BankMovement movement)
        {
            _cardMovements.Add(movement);
            int old = 0;
            while (old < _cardMovements.Count && movement.Date.WeeksSince(_cardMovements[old].Date) > KeptWeeks)
            {
                old++;
            }

            if (old > 0)
            {
                _cardMovements.RemoveRange(0, old);
            }
        }

        private readonly List<SavingsGoal> _goals = new List<SavingsGoal>();

        /// <summary>Tus metas de ahorro (D6-3c), en el orden en que las abriste.</summary>
        public IReadOnlyList<SavingsGoal> Goals => _goals;

        /// <summary>El número que lleva la próxima meta que abras.</summary>
        public int NextGoalId { get; internal set; } = 1;

        /// <summary>Qué parte del sueldo se aparta apenas llega (0 = nada, 0,1 = el 10 %). Lo eliges tú.</summary>
        public double AsideRate { get; internal set; }

        /// <summary>Lo que tienes ahorrado en todas tus metas, en dinero de hoy.</summary>
        public decimal Saved
        {
            get
            {
                decimal total = 0;
                foreach (SavingsGoal goal in _goals)
                {
                    total += goal.Balance;
                }

                return total;
            }
        }

        internal void AddGoal(SavingsGoal goal) => _goals.Add(goal);

        internal void RemoveGoal(SavingsGoal goal) => _goals.Remove(goal);

        /// <summary>
        /// Cuántos avisos del banco no has mirado en la app del banco de tu celular (D6-1d): cada
        /// plata que te llega deja uno; se ponen en cero al abrir la app.
        /// </summary>
        public int UnreadNotices { get; internal set; }

        /// <summary>
        /// Si un movimiento deja aviso en el celular: la plata que te llega (el sueldo, la pensión,
        /// el Seguro de Cesantía, una devolución). Lo que sale no avisa, y tampoco el depósito con
        /// que abriste la cuenta.
        /// </summary>
        public static bool IsNotice(BankMovement movement) =>
            movement.Amount > 0 && movement.Id != BankRules.OpeningDeposit;

        /// <summary>Miraste los avisos en la app del banco.</summary>
        public void ReadNotices() => UnreadNotices = 0;

        /// <summary>Anota un movimiento y borra los que tienen más de dos años.</summary>
        public void Add(BankMovement movement)
        {
            _movements.Add(movement);
            if (IsNotice(movement))
            {
                UnreadNotices++;
            }

            int old = 0;
            while (old < _movements.Count && movement.Date.WeeksSince(_movements[old].Date) > KeptWeeks)
            {
                old++;
            }

            if (old > 0)
            {
                _movements.RemoveRange(0, old);
            }
        }
    }
}
