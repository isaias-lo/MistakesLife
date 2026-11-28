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
