using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La cuenta del banco con su cartola, guardada (desde la versión 51 del formato).</summary>
    internal sealed class BankAccountData
    {
        public string BankId { get; set; } = "";

        public int OpenedWeek { get; set; }

        public List<BankMovementData> Movements { get; set; } = new List<BankMovementData>();

        /// <summary>Los avisos del banco sin mirar en el celular (desde la versión 53).</summary>
        public int UnreadNotices { get; set; }

        /// <summary>El puntaje, los meses seguidos al día y los puntajes de cada mes (desde la versión 54).</summary>
        public int CreditScore { get; set; }

        public int MonthsOnTime { get; set; }

        public List<int> ScoreHistory { get; set; } = new List<int>();

        /// <summary>La tarjeta de crédito y su cupo (desde la versión 55).</summary>
        public string? Card { get; set; }

        public decimal CardLimit { get; set; }
    }
}
