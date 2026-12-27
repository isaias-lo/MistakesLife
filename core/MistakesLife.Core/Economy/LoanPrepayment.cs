namespace MistakesLife.Core.Economy
{
    /// <summary>Lo que pasa si adelanta una parte de su crédito de consumo (o todo): lo que paga y lo que se ahorra.</summary>
    public sealed class LoanPrepayment
    {
        public LoanPrepayment(decimal amount, decimal fee, bool all, decimal installmentNow, decimal installmentAfter, decimal saved, int remaining)
        {
            Amount = amount;
            Fee = fee;
            All = all;
            InstallmentNow = installmentNow;
            InstallmentAfter = installmentAfter;
            Saved = saved;
            Remaining = remaining;
        }

        /// <summary>Lo que baja de la deuda.</summary>
        public decimal Amount { get; }

        /// <summary>Lo que cobra el banco por pagarle antes.</summary>
        public decimal Fee { get; }

        /// <summary>Si con esto termina de pagar.</summary>
        public bool All { get; }

        /// <summary>La cuota de hoy.</summary>
        public decimal InstallmentNow { get; }

        /// <summary>La cuota que quedaría (0 si termina).</summary>
        public decimal InstallmentAfter { get; }

        /// <summary>Lo que deja de pagar en intereses, ya descontado lo que cobra el banco.</summary>
        public decimal Saved { get; }

        /// <summary>Las cuotas que quedan.</summary>
        public int Remaining { get; }
    }
}
