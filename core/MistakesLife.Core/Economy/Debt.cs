namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una deuda de un personaje: cuánto debe hoy, cuántas cuotas le quedan y
    /// cuántos meses seguidos lleva sin pagar.
    /// </summary>
    public sealed class Debt
    {
        public Debt(string typeId, decimal balance, int remainingInstallments, double priceIndex)
        {
            TypeId = typeId;
            Balance = balance;
            RemainingInstallments = remainingInstallments;
            TotalInstallments = remainingInstallments;
            PriceIndex = priceIndex;
        }

        /// <summary>Tipo de deuda del paquete del país, por ejemplo "deuda.chile.cae".</summary>
        public string TypeId { get; }

        /// <summary>Lo que debe hoy, a precios de hoy.</summary>
        public decimal Balance { get; set; }

        /// <summary>Cuotas que le quedan por pagar.</summary>
        public int RemainingInstallments { get; set; }

        /// <summary>
        /// Cuántas cuotas tenía el plan de pago cuando empezó (o cuando se repactó), para mostrar
        /// cuántas lleva pagadas (idea 23 de Dinero). 0 si no se sabe (una deuda de un guardado viejo).
        /// </summary>
        public int TotalInstallments { get; set; }

        /// <summary>Meses seguidos sin pagar la cuota.</summary>
        public int MonthsLate { get; set; }

        /// <summary>
        /// La tasa anual propia de esta deuda (la que le dio su banco a un crédito hipotecario, D7b-2a-3),
        /// o null si tiene la del tipo de deuda.
        /// </summary>
        public double? AnnualRate { get; set; }

        /// <summary>Empieza un plan de pago nuevo (un crédito más, una repactación): todas sus cuotas por pagar.</summary>
        public void StartPlan(int installments)
        {
            RemainingInstallments = installments;
            TotalInstallments = installments;
        }

        /// <summary>Índice de precios del último mes (para reajustar las deudas reajustables).</summary>
        public double PriceIndex { get; set; }
    }
}
