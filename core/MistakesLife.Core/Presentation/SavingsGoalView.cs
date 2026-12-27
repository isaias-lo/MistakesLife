using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una meta de ahorro tuya (D6-3c): para qué es, cuánto lleva, dónde está guardada, si ya se
    /// cumplió y lo que puedes hacer con ella (guardar más, sacar, cerrar).
    /// </summary>
    public sealed class SavingsGoalView
    {
        public SavingsGoalView(int id, string name, string balanceLabel, string targetLabel, int percent, string detail, string status, IReadOnlyList<string> gains, IReadOnlyList<SavingsAmountView> deposits, string withdrawLabel, bool canClose)
        {
            Id = id;
            Name = name;
            BalanceLabel = balanceLabel;
            TargetLabel = targetLabel;
            Percent = percent;
            Detail = detail;
            Status = status;
            Gains = gains;
            Deposits = deposits;
            WithdrawLabel = withdrawLabel;
            CanClose = canClose;
        }

        /// <summary>El número de la meta (el que se pasa a LifePresenter.SaveInGoal y los demás).</summary>
        public int Id { get; }

        /// <summary>El id de la meta (meta.emergencia), para su dibujo.</summary>
        public string KindId { get; set; } = string.Empty;

        /// <summary>"Si pierdes la pega, hoy vives 5 meses con esto." (solo la de emergencia; si no, vacío).</summary>
        public string MonthsLabel { get; set; } = string.Empty;

        /// <summary>"Por si pasa algo".</summary>
        public string Name { get; }

        /// <summary>Lo que lleva: "$1.020.000".</summary>
        public string BalanceLabel { get; }

        /// <summary>"de $2.550.000", o vacío si no tiene monto.</summary>
        public string TargetLabel { get; }

        /// <summary>Cuánto lleva de la meta, de 0 a 100; -1 si no tiene monto.</summary>
        public int Percent { get; }

        /// <summary>Dónde está: "En cuenta de ahorro." o "En depósito a plazo a 365 días."</summary>
        public string Detail { get; }

        /// <summary>"Vence el 14 de marzo. Si no lo sacas, se renueva solo.", "¡Meta cumplida!" o vacío.</summary>
        public string Status { get; }

        /// <summary>Lo que ganas con esta meta (en verde).</summary>
        public IReadOnlyList<string> Gains { get; }

        /// <summary>Cuánto puedes guardar ahora (vacío si no tienes plata o el depósito está corriendo).</summary>
        public IReadOnlyList<SavingsAmountView> Deposits { get; }

        /// <summary>"Sacar todo" o "Sacarlo al vencer"; vacío si no hay nada que sacar o ya lo pediste.</summary>
        public string WithdrawLabel { get; }

        /// <summary>Si se puede cerrar (está vacía).</summary>
        public bool CanClose { get; }
    }
}
