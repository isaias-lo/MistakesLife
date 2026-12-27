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
        public MoneyView(string balanceLabel, IReadOnlyList<MoneyLineView> lines, string spentLabel, string shareLabel, IReadOnlyList<MoneyLineView> debts)
        {
            BalanceLabel = balanceLabel;
            Lines = lines;
            SpentLabel = spentLabel;
            ShareLabel = shareLabel;
            Debts = debts;
        }

        /// <summary>Lo que tienes hoy en la cuenta ("$120.000").</summary>
        public string BalanceLabel { get; }

        /// <summary>La cartola: primero lo que entró y después lo que salió. Vacía si nada se movió.</summary>
        public IReadOnlyList<MoneyLineView> Lines { get; }

        /// <summary>Cuánto salió en total el último mes ("-$480.000"); vacío si nada salió.</summary>
        public string SpentLabel { get; }

        /// <summary>"El mes te costó el 72 % de tu sueldo"; vacío si no tienes sueldo.</summary>
        public string ShareLabel { get; }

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

        /// <summary>
        /// Tu colchón (idea 21): cuántos meses vives con lo que tienes si mañana te quedas sin sueldo,
        /// con tus gastos del último mes ("3 meses", "Menos de un mes"). Vacío si no tienes gastos.
        /// </summary>
        public string CushionLabel { get; set; } = string.Empty;

        /// <summary>Cómo está tu colchón: <see cref="CushionShort"/>, <see cref="CushionTight"/> o <see cref="CushionFine"/>.</summary>
        public string CushionLevel { get; set; } = string.Empty;

        /// <summary>La palabra del colchón ("corto", "justo", "bien"), para que el color no vaya solo.</summary>
        public string CushionWord { get; set; } = string.Empty;

        /// <summary>Lo largo de la barra del colchón, de 0 a 1 (lleno a los seis meses que recomiendan).</summary>
        public double CushionShare { get; set; }

        /// <summary>
        /// Tu mes contra el anterior (idea 22): 1 si gastaste más, -1 si gastaste menos, 0 si casi lo
        /// mismo. Solo vale si <see cref="TrendLabel"/> no está vacío.
        /// </summary>
        public int TrendDirection { get; set; }

        /// <summary>"En noviembre gastaste 12 % más que en octubre". Vacío sin dos meses completos con gastos.</summary>
        public string TrendLabel { get; set; } = string.Empty;

        /// <summary>"Lo que más subió: gastos personales". Vacío si nada cambió.</summary>
        public string TrendNote { get; set; } = string.Empty;

        /// <summary>Tus deudas con su cuenta regresiva (idea 23).</summary>
        public IReadOnlyList<DebtPlanView> DebtPlans { get; set; } = new List<DebtPlanView>();

        /// <summary>El título de lo que se cobra pronto (idea 24): "Lo que se cobra en julio".</summary>
        public string DueTitle { get; set; } = string.Empty;

        /// <summary>Lo que se cobra ese mes y te deja atrasado si no lo pagas: arriendo, cuotas, cuentas atrasadas.</summary>
        public IReadOnlyList<MoneyLineView> Due { get; set; } = new List<MoneyLineView>();

        /// <summary>"Con lo que tienes, te alcanza" o "Te faltan $120.000 para pagarlo todo".</summary>
        public string DueNote { get; set; } = string.Empty;

        /// <summary>Si lo que tienes no alcanza para lo que se cobra.</summary>
        public bool DueShort { get; set; }

        /// <summary>Colchón de menos de un mes.</summary>
        public const string CushionShort = "corto";

        /// <summary>Colchón de uno a dos meses.</summary>
        public const string CushionTight = "justo";

        /// <summary>Colchón de tres meses o más.</summary>
        public const string CushionFine = "bien";

        /// <summary>Timbre de un mes con todo pagado.</summary>
        public const string StampPaid = "pagada";

        /// <summary>Timbre de un mes con cuentas o cuotas atrasadas.</summary>
        public const string StampLate = "atrasada";
    }
}
