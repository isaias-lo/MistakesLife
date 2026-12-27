using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu banco (D6-1b): la cuenta que abriste, la cartola mes a mes y lo que tienes guardado
    /// en el Seguro de Cesantía. Cada línea es un movimiento que de verdad pasó.
    /// </summary>
    public sealed class BankView
    {
        public BankView(string kind, string initials, string bankName, string accountLabel, string openedLabel, string balanceLabel, IReadOnlyList<BankMonthView> months, string unemploymentFundLabel,
            IReadOnlyList<MoneyLineView> yearIncome, string yearIncomeLabel)
        {
            Kind = kind;
            Initials = initials;
            YearIncome = yearIncome;
            YearIncomeLabel = yearIncomeLabel;
            BankName = bankName;
            AccountLabel = accountLabel;
            OpenedLabel = openedLabel;
            BalanceLabel = balanceLabel;
            Months = months;
            UnemploymentFundLabel = unemploymentFundLabel;
        }

        /// <summary>"estatal", "grande" o "digital" (para el color de su logo).</summary>
        public string Kind { get; }

        /// <summary>"BN": las iniciales para su logo.</summary>
        public string Initials { get; }

        /// <summary>Lo que te entró los últimos 12 meses, por causa, de lo más grande a lo más chico (sin préstamos ni el efectivo del principio).</summary>
        public IReadOnlyList<MoneyLineView> YearIncome { get; }

        /// <summary>El total del año ("+$8.904.000"); vacío si no entró nada.</summary>
        public string YearIncomeLabel { get; }

        /// <summary>"Banco Nacional".</summary>
        public string BankName { get; }

        /// <summary>"Cuenta vista".</summary>
        public string AccountLabel { get; }

        /// <summary>"Abierta el 18 de marzo del año 27".</summary>
        public string OpenedLabel { get; }

        /// <summary>El saldo de hoy con su signo ("$1.248.300" o "-$86.400").</summary>
        public string BalanceLabel { get; }

        /// <summary>La cartola, del mes más nuevo al más viejo (como mucho dos años).</summary>
        public IReadOnlyList<BankMonthView> Months { get; }

        /// <summary>Lo que tienes en tu cuenta del Seguro de Cesantía a precios de hoy; vacío si no tienes nada ahí.</summary>
        public string UnemploymentFundLabel { get; }

        /// <summary>Tu nombre como va en la tarjeta del banco ("Camila Rojas").</summary>
        public string HolderName { get; set; } = string.Empty;

        /// <summary>El id de tu banco ("banco.chile.nacional"): de ahí su logo (07-12-2026).</summary>
        public string BankId { get; set; } = string.Empty;

        /// <summary>El nombre de tu tarjeta de crédito ("Gold"); vacío si no tienes.</summary>
        public string CardName { get; set; } = string.Empty;

        /// <summary>
        /// El nivel de tu tarjeta de crédito entre las de tu país, desde 0 (la más básica: en Chile
        /// la Clásica, después Gold, Platinum y Black), o -1 si no tienes. Para su color.
        /// </summary>
        public int CardTier { get; set; } = -1;

        /// <summary>Si el banco te bloqueó la tarjeta: estás en el registro de morosos o tienes una cuota atrasada.</summary>
        public bool CardBlocked { get; set; }

        /// <summary>Las puertas del banco, cada una con su dato de hoy (ver <see cref="BankDoorView"/>).</summary>
        public IReadOnlyList<BankDoorView> Doors { get; set; } = new List<BankDoorView>();

        /// <summary>Lo que puedes hacer hoy, con su verbo; lo que no te darían va al final, apagado (26-12-2026).</summary>
        public IReadOnlyList<BankActionView> Actions { get; set; } = new List<BankActionView>();

        /// <summary>Lo que más conviene mirar hoy, con su botón; null si no hay nada que decir.</summary>
        public BankHighlightView? Highlight { get; set; }
    }
}
