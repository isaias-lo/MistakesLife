namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Lo que costaría comprar una vivienda con crédito hipotecario (D7b): el pie, lo que presta el
    /// banco, el dividendo de cada mes y qué parte del sueldo se lleva. Los montos en "Units" van en
    /// la unidad del país (UF); los demás, en pesos de hoy.
    /// </summary>
    public sealed class PurchaseQuote
    {
        public PurchaseQuote(decimal unitPrice, decimal unitValue, double downShare, int years, decimal unitDownPayment, decimal unitLoan,
            decimal unitPayment, decimal payment, decimal costs, decimal net, double paymentShare)
        {
            UnitPrice = unitPrice;
            UnitValue = unitValue;
            DownShare = downShare;
            Years = years;
            UnitDownPayment = unitDownPayment;
            UnitLoan = unitLoan;
            UnitPayment = unitPayment;
            Payment = payment;
            Costs = costs;
            Net = net;
            PaymentShare = paymentShare;
        }

        /// <summary>El precio en la unidad del país.</summary>
        public decimal UnitPrice { get; }

        /// <summary>Cuánto vale hoy una unidad en pesos (la UF de hoy).</summary>
        public decimal UnitValue { get; }

        /// <summary>El precio en pesos de hoy.</summary>
        public decimal Price => UnitPrice * UnitValue;

        /// <summary>Parte del precio que se pone de pie (0.2 = 20 %).</summary>
        public double DownShare { get; }

        /// <summary>Años del crédito.</summary>
        public int Years { get; }

        /// <summary>El pie en la unidad del país.</summary>
        public decimal UnitDownPayment { get; }

        /// <summary>El pie en pesos de hoy.</summary>
        public decimal DownPayment => UnitDownPayment * UnitValue;

        /// <summary>Lo que presta el banco, en la unidad del país.</summary>
        public decimal UnitLoan { get; }

        /// <summary>El dividendo de cada mes con los seguros, en la unidad del país.</summary>
        public decimal UnitPayment { get; }

        /// <summary>El dividendo de cada mes con los seguros, en pesos de hoy.</summary>
        public decimal Payment { get; }

        /// <summary>Los gastos de compra (notaría, Conservador, tasación, estudio de títulos), en pesos de hoy.</summary>
        public decimal Costs { get; }

        /// <summary>Su sueldo líquido del último mes (0 sin trabajo).</summary>
        public decimal Net { get; }

        /// <summary>Qué parte del sueldo líquido se lleva el dividendo (1 o más si no tiene sueldo).</summary>
        public double PaymentShare { get; }
    }
}
