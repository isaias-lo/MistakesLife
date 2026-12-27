using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// En qué se fue la plata de un mes de la cartola (opción 3A, aprobada por Isaias el 26-12-2026):
    /// un grupo de tu presupuesto (casa, comida, moverte...), cuánto de cada $100 se llevó y sus
    /// movimientos. Todo sale de lo que de verdad se cobró en la cuenta.
    /// </summary>
    public sealed class BankMonthGroupView
    {
        public BankMonthGroupView(string id, string title, string amountLabel, int percent, string shareLabel, IReadOnlyList<MoneyLineView> lines, string changeLabel)
        {
            Id = id;
            Title = title;
            AmountLabel = amountLabel;
            Percent = percent;
            ShareLabel = shareLabel;
            Lines = lines;
            ChangeLabel = changeLabel;
        }

        /// <summary>"casa", "comida", "moverte", "tu", "deudas", "ahorro" u "otros".</summary>
        public string Id { get; }

        /// <summary>"Casa".</summary>
        public string Title { get; }

        /// <summary>"$397.313".</summary>
        public string AmountLabel { get; }

        /// <summary>Qué parte de todo lo que salió, de 0 a 100: el largo de su barra.</summary>
        public int Percent { get; }

        /// <summary>"$56 de cada $100".</summary>
        public string ShareLabel { get; }

        /// <summary>Sus movimientos, del más grande al más chico.</summary>
        public IReadOnlyList<MoneyLineView> Lines { get; }

        /// <summary>"Cambiar algo de la casa": lleva a tu presupuesto. Vacío si ahí no hay nada que cambiar.</summary>
        public string ChangeLabel { get; }
    }
}
