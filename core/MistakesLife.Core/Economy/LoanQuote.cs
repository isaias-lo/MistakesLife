namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La simulación de un crédito de consumo (D6-2b): lo que pide, lo que pagaría y lo que
    /// contesta el banco. Todo en dinero de hoy.
    /// </summary>
    public sealed class LoanQuote
    {
        public LoanQuote(decimal amount, int months, decimal tax, decimal previous, decimal installment, decimal total, double annualRate, decimal net, decimal otherDues, ConsumerLoanRules.Refusal refusal, decimal offer)
        {
            Amount = amount;
            Months = months;
            Tax = tax;
            Previous = previous;
            Installment = installment;
            Total = total;
            AnnualRate = annualRate;
            Net = net;
            OtherDues = otherDues;
            Refusal = refusal;
            Offer = offer;
        }

        /// <summary>Lo que pide (lo que le llega a la cuenta).</summary>
        public decimal Amount { get; }

        /// <summary>En cuántas cuotas.</summary>
        public int Months { get; }

        /// <summary>El impuesto al crédito, que se suma a lo que debe.</summary>
        public decimal Tax { get; }

        /// <summary>Lo que ya debía en su crédito de consumo (se junta con el nuevo).</summary>
        public decimal Previous { get; }

        /// <summary>La cuota de cada mes.</summary>
        public decimal Installment { get; }

        /// <summary>Lo que pagaría en total (todas las cuotas).</summary>
        public decimal Total { get; }

        /// <summary>El interés al año (0,3 = 30 %).</summary>
        public double AnnualRate { get; }

        /// <summary>Su sueldo líquido del último mes.</summary>
        public decimal Net { get; }

        /// <summary>Lo que ya paga al mes en sus otras deudas.</summary>
        public decimal OtherDues { get; }

        /// <summary>Por qué el banco no presta (None si presta).</summary>
        public ConsumerLoanRules.Refusal Refusal { get; }

        /// <summary>Lo más que sí le prestaría en esas cuotas, si no presta lo pedido (0 si nada).</summary>
        public decimal Offer { get; }

        /// <summary>Si el banco presta.</summary>
        public bool Approved => Refusal == ConsumerLoanRules.Refusal.None;
    }
}
