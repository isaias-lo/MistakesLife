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

        /// <summary>Lo que se paga con la tarjeta, cómo se paga y lo cargado (también desde la versión 55).</summary>
        public List<string> CardExpenses { get; set; } = new List<string>();

        /// <summary>Si paga solo el mínimo (al revés, para que lo de siempre, pagar el total, no se escriba).</summary>
        public bool CardPaysMinimum { get; set; }

        public decimal CardUnbilled { get; set; }

        public decimal CardStatement { get; set; }

        public decimal CardStatementPaid { get; set; }

        public List<BankMovementData> CardMovements { get; set; } = new List<BankMovementData>();

        /// <summary>Las metas de ahorro (D6-3c).</summary>
        public List<SavingsGoalData> Goals { get; set; } = new List<SavingsGoalData>();

        public int NextGoalId { get; set; } = 1;

        public double AsideRate { get; set; }
    }
}
