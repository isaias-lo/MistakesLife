namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que pide el banco y si ya lo tienes: el sueldo, el contrato, el puntaje.</summary>
    public sealed class BankRequirementView
    {
        public BankRequirementView(string text, bool met)
        {
            Text = text;
            Met = met;
        }

        /// <summary>"Un trabajo con contrato".</summary>
        public string Text { get; }

        /// <summary>Tu dato de hoy y lo que piden: "Llevas 4 meses, piden 6" (vacío si no hace falta).</summary>
        public string Detail { get; set; } = string.Empty;

        /// <summary>Si ya cumples (se escribe con su palabra, nunca solo con el color).</summary>
        public bool Met { get; }
    }
}
