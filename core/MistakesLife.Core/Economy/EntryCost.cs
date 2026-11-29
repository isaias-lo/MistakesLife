namespace MistakesLife.Core.Economy
{
    /// <summary>Lo que cuesta entrar a una vivienda arrendada por aviso, a precios de hoy (D7a).</summary>
    public sealed class EntryCost
    {
        public EntryCost(decimal deposit, decimal advance, decimal agencyFee)
        {
            Deposit = deposit;
            Advance = advance;
            AgencyFee = agencyFee;
        }

        /// <summary>La garantía: se devuelve al irse cuando termina el contrato.</summary>
        public decimal Deposit { get; }

        /// <summary>Los meses de arriendo que se pagan por adelantado.</summary>
        public decimal Advance { get; }

        /// <summary>La comisión de la corredora con su impuesto (0 si arriendas directo al dueño).</summary>
        public decimal AgencyFee { get; }

        public decimal Total => Deposit + Advance + AgencyFee;
    }
}
