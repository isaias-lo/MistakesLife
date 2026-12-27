namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una meta que puedes abrir (D6-3c): para qué, cuánto suele hacer falta y dónde conviene guardarla.
    /// </summary>
    public sealed class SavingsGoalKindView
    {
        public SavingsGoalKindView(string id, string name, string note, string targetLabel, string productId, string productName)
        {
            Id = id;
            Name = name;
            Note = note;
            TargetLabel = targetLabel;
            ProductId = productId;
            ProductName = productName;
        }

        /// <summary>El id de la meta (meta.emergencia).</summary>
        public string Id { get; }

        /// <summary>"Te alcanza hoy." o "Guardando lo que te quedó en enero, llegas en 4 meses." (o vacío).</summary>
        public string ReachLabel { get; set; } = string.Empty;

        /// <summary>"Por si pasa algo".</summary>
        public string Name { get; }

        /// <summary>"3 sueldos, por si pierdes la pega."</summary>
        public string Note { get; }

        /// <summary>"$2.550.000", o vacío si no tiene monto.</summary>
        public string TargetLabel { get; }

        /// <summary>Dónde conviene guardarla (el producto que se propone).</summary>
        public string ProductId { get; }

        /// <summary>"Cuenta de ahorro".</summary>
        public string ProductName { get; }
    }
}
