using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu tarjeta de crédito en uso (D6-2c): cuánto cupo te queda, lo que llevas este mes, lo que
    /// debes, el último estado de cuenta, si pagas el total o el mínimo, qué gastos del mes le
    /// cargas y lo último que compraste con ella.
    /// </summary>
    public sealed class CardUseView
    {
        public CardUseView(string availableLabel, string unbilledLabel, string debtLabel, string statementLabel, bool paysFull, string fullLabel, string minimumLabel, string minimumNote, IReadOnlyList<CardExpenseView> expenses, string expensesNote, IReadOnlyList<MoneyLineView> movements)
        {
            AvailableLabel = availableLabel;
            UnbilledLabel = unbilledLabel;
            DebtLabel = debtLabel;
            StatementLabel = statementLabel;
            PaysFull = paysFull;
            FullLabel = fullLabel;
            MinimumLabel = minimumLabel;
            MinimumNote = minimumNote;
            Expenses = expenses;
            ExpensesNote = expensesNote;
            Movements = movements;
        }

        /// <summary>"$2.417.917": lo que todavía puedes gastar con ella.</summary>
        public string SpendableLabel { get; set; } = string.Empty;

        /// <summary>"Usaste $320.000 de $2.737.917".</summary>
        public string UsedLabel { get; set; } = string.Empty;

        /// <summary>Qué parte del cupo usaste, de 0 a 1: el largo de su barra.</summary>
        public float UsedShare { get; set; }

        /// <summary>Cuánto pagas cada mes, con lo que pasa si pagas todo o el mínimo.</summary>
        public CardPayView? Pay { get; set; }

        /// <summary>"Te quedan $1.230.000 de cupo".</summary>
        public string AvailableLabel { get; }

        /// <summary>"Este mes llevas $180.000. Se cobra al empezar el mes que viene." o vacío.</summary>
        public string UnbilledLabel { get; }

        /// <summary>"Debes $420.000 en la tarjeta, que cobra 40 % al año." o vacío.</summary>
        public string DebtLabel { get; }

        /// <summary>El último estado de cuenta y cómo se pagó, o vacío.</summary>
        public string StatementLabel { get; }

        /// <summary>Si pagas el total cada mes (si no, el mínimo).</summary>
        public bool PaysFull { get; }

        /// <summary>"Pagar el total".</summary>
        public string FullLabel { get; }

        /// <summary>"Pagar el mínimo".</summary>
        public string MinimumLabel { get; }

        /// <summary>Qué pasa con cada forma de pagar (el mínimo y el interés).</summary>
        public string MinimumNote { get; }

        /// <summary>Los gastos del mes que puedes pagar con la tarjeta, cada uno con si ya lo haces.</summary>
        public IReadOnlyList<CardExpenseView> Expenses { get; }

        /// <summary>Lo que se dice si todavía no tienes gastos que cargarle.</summary>
        public string ExpensesNote { get; }

        /// <summary>Lo último que cargaste, del más nuevo al más viejo.</summary>
        public IReadOnlyList<MoneyLineView> Movements { get; }
    }
}
