using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu presupuesto (D6-3b, forma A elegida por Isaias el 28-11-2026): en qué se va tu sueldo
    /// cada mes, por grupos, y cada gasto con sus opciones y lo que ganas y pierdes con cada una.
    /// </summary>
    public sealed class BudgetView
    {
        public BudgetView(string incomeLabel, int spentPercent, string leftLabel, bool isShort, IReadOnlyList<BudgetGroupView> groups)
        {
            IncomeLabel = incomeLabel;
            SpentPercent = spentPercent;
            LeftLabel = leftLabel;
            Short = isShort;
            Groups = groups;
        }

        /// <summary>"sueldo $850.000", o vacío si no tienes sueldo.</summary>
        public string IncomeLabel { get; }

        /// <summary>Cuánto de tu sueldo se va en estos gastos, en %; -1 si no tienes sueldo.</summary>
        public int SpentPercent { get; }

        /// <summary>Lo que te queda al mes: "$143.276" (o "-$20.000" si no alcanza).</summary>
        public string LeftLabel { get; }

        /// <summary>Si los gastos son más que el sueldo (no te alcanza).</summary>
        public bool Short { get; }

        public IReadOnlyList<BudgetGroupView> Groups { get; }
    }
}
