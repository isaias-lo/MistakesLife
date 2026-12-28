using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu mesa" (Tu dinero con vida, opción 1A con las ideas 1, 2, 4 y 5): tu plata como objetos sobre la mesa,
    /// tu mes en una frase, una sola propuesta y lo que puedes hacer. La mesa cambia con tu vida: el chanchito
    /// crece con lo que guardas y las cuentas se amontonan si te atrasas.
    /// </summary>
    public sealed class MoneyTableView
    {
        /// <summary>Boletas que caben en la mesa.</summary>
        public const int MaxBills = 4;

        public MoneyTableView(string balanceTitle, string balanceLabel, IReadOnlyList<MoneyThingView> things, MoneyMonthView month, MoneyProposalView? proposal, IReadOnlyList<MoneyDoorView> doors)
        {
            BalanceTitle = balanceTitle;
            BalanceLabel = balanceLabel;
            Things = things;
            Month = month;
            Proposal = proposal;
            Doors = doors;
        }

        /// <summary>"Tienes en la cuenta" o "Tienes en efectivo".</summary>
        public string BalanceTitle { get; }

        public string BalanceLabel { get; }

        /// <summary>Lo que hay hoy sobre la mesa (el sobre solo sale si te pagan; la tarjeta, si tienes una o debes).</summary>
        public IReadOnlyList<MoneyThingView> Things { get; }

        public MoneyMonthView Month { get; }

        /// <summary>Null si no hay nada que convenga mirar: no se inventa una.</summary>
        public MoneyProposalView? Proposal { get; }

        /// <summary>Hasta tres cosas para hacer, cada una con su verbo.</summary>
        public IReadOnlyList<MoneyDoorView> Doors { get; }

        /// <summary>Qué tan lleno está el chanchito, de 0 (vacío) a 1 (seis meses de tus gastos guardados).</summary>
        public double PiggyLevel { get; set; }

        /// <summary>Cuántas boletas hay sobre la mesa.</summary>
        public int Bills { get; set; }

        /// <summary>Cuánto te atrasaste: 0 nada, 1 un poco, 2 las cuentas tapan la mesa.</summary>
        public int Overdue { get; set; }

        /// <summary>La tarjeta que se ve (el id de la tuya), o vacío.</summary>
        public string CardId { get; set; } = string.Empty;

        /// <summary>Si debes un crédito: su hoja está sobre la mesa.</summary>
        public bool Loan { get; set; }

        /// <summary>Qué pago es el último que llegó: si cambia, el sobre cae a la mesa (idea 2). Vacío sin sueldo.</summary>
        public string PaymentKey { get; set; } = string.Empty;

        /// <summary>Tus metas de ahorro, para su foto (idea 5).</summary>
        public IReadOnlyList<SavingsGoalView> Goals { get; set; } = Array.Empty<SavingsGoalView>();
    }
}
