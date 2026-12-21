namespace MistakesLife.Core.Economy
{
    /// <summary>Cómo quedaría el crédito si lo repactas alargándolo unos años (idea 2, D7b-3d-3), en pesos de hoy.</summary>
    public sealed class MortgageRescheduleQuote
    {
        public MortgageRescheduleQuote(int years, decimal installment, decimal extraTotal, int months)
        {
            Years = years;
            Installment = installment;
            ExtraTotal = extraTotal;
            Months = months;
        }

        /// <summary>Los años que se suman al crédito (0 = mismo plazo).</summary>
        public int Years { get; }

        /// <summary>La cuota nueva de cada mes (sin seguros).</summary>
        public decimal Installment { get; }

        /// <summary>Cuánto más pagas en total que pagando lo atrasado de una vez, por alargar el crédito.</summary>
        public decimal ExtraTotal { get; }

        /// <summary>Los meses que te quedarían por pagar.</summary>
        public int Months { get; }
    }
}
