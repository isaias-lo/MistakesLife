namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una deuda con su cuenta regresiva (idea 23 de Dinero): cuánto debes, cuántas cuotas llevas
    /// de cuántas, en qué mes terminas de pagar y la barra de lo pagado.
    /// </summary>
    public sealed class DebtPlanView
    {
        public DebtPlanView(string id, string label, string balanceLabel, string plan, string left, double paidShare, bool late)
        {
            Id = id;
            Label = label;
            BalanceLabel = balanceLabel;
            Plan = plan;
            Left = left;
            PaidShare = paidShare;
            Late = late;
        }

        /// <summary>El tipo de deuda ("deuda.chile.consumo").</summary>
        public string Id { get; }

        /// <summary>Su nombre ("Crédito de consumo").</summary>
        public string Label { get; }

        /// <summary>Lo que debes hoy ("$1.240.000").</summary>
        public string BalanceLabel { get; }

        /// <summary>
        /// "Llevas 9 de 24 cuotas · terminas en marzo · 31 años", "Te quedan 15 cuotas · ...", "Pago
        /// mínimo $25.000 al mes" (tarjeta o línea, que no tienen fin) o "cuotas atrasadas: 2".
        /// </summary>
        public string Plan { get; }

        /// <summary>La palabra de la barra: "15 por pagar". Vacía si la deuda no tiene cuotas.</summary>
        public string Left { get; }

        /// <summary>Cuánto del plan ya pagaste, de 0 a 1; -1 si no se sabe (sin barra).</summary>
        public double PaidShare { get; }

        /// <summary>Si tiene cuotas atrasadas.</summary>
        public bool Late { get; }
    }
}
