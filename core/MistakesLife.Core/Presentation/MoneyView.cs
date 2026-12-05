using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu dinero" para la pantalla (docs/diseno-app.md): lo que tienes, la cartola del último mes
    /// y lo que debes. Regla de Isaias, nada se inventa: solo aparecen las líneas que de verdad
    /// se movieron (el sueldo que se pagó, los gastos que se cobraron, las cuotas de las deudas).
    /// </summary>
    public sealed class MoneyView
    {
        public MoneyView(string balanceLabel, IReadOnlyList<MoneyLineView> lines, string spentLabel, string daysLabel, IReadOnlyList<MoneyLineView> debts)
        {
            BalanceLabel = balanceLabel;
            Lines = lines;
            SpentLabel = spentLabel;
            DaysLabel = daysLabel;
            Debts = debts;
        }

        /// <summary>Lo que tienes hoy en la cuenta ("$120.000").</summary>
        public string BalanceLabel { get; }

        /// <summary>La cartola: primero lo que entró y después lo que salió. Vacía si nada se movió.</summary>
        public IReadOnlyList<MoneyLineView> Lines { get; }

        /// <summary>Cuánto salió en total el último mes ("-$480.000"); vacío si nada salió.</summary>
        public string SpentLabel { get; }

        /// <summary>"El mes te costó 22 días de sueldo"; vacío si no tienes sueldo.</summary>
        public string DaysLabel { get; }

        /// <summary>Lo que debes: una línea por deuda, con el saldo pendiente.</summary>
        public IReadOnlyList<MoneyLineView> Debts { get; }

        /// <summary>El título de la boleta del mes (D15-3h): "Boleta de enero".</summary>
        public string MonthLabel { get; set; } = string.Empty;

        /// <summary>El timbre de la boleta: <see cref="StampPaid"/>, <see cref="StampLate"/> o vacío si no hubo gastos.</summary>
        public string Stamp { get; set; } = string.Empty;

        /// <summary>La palabra del timbre: "Pagada" o "Atrasada" (el color nunca va solo).</summary>
        public string StampLabel { get; set; } = string.Empty;

        /// <summary>Lo que tienes, en número, para que la pantalla lo haga subir contando.</summary>
        public decimal Balance { get; set; }

        /// <summary>Lo último que te entró (tu sueldo líquido), en número; 0 si no hay.</summary>
        public decimal LastIncome { get; set; }

        /// <summary>Lo último que te entró, escrito: "+$1.298.889 · Sueldo líquido". Vacío si no hay.</summary>
        public string LastIncomeLabel { get; set; } = string.Empty;

        /// <summary>Tu plata al cierre de cada uno de los últimos meses, del más viejo al de hoy. Vacía sin cuenta o con menos de tres meses.</summary>
        public IReadOnlyList<MoneyPointView> History { get; set; } = new List<MoneyPointView>();

        /// <summary>Por qué bajó tu plata en el mes marcado: "sept: te quedaste sin sueldo". Vacío si nunca bajó.</summary>
        public string HistoryNote { get; set; } = string.Empty;

        /// <summary>Si hay liquidación de sueldo para abrir desde "Sueldo líquido".</summary>
        public bool HasPayslip { get; set; }

        /// <summary>Lo que dice la puerta a tu banco: "Banco Nacional · puntaje 612". Vacío sin cuenta.</summary>
        public string BankNote { get; set; } = string.Empty;

        /// <summary>Lo que dice la puerta a tu presupuesto: "Gastas el 9 % de tu sueldo". Vacío sin presupuesto.</summary>
        public string BudgetNote { get; set; } = string.Empty;

        /// <summary>Timbre de un mes con todo pagado.</summary>
        public const string StampPaid = "pagada";

        /// <summary>Timbre de un mes con cuentas o cuotas atrasadas.</summary>
        public const string StampLate = "atrasada";
    }
}
