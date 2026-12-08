namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un mes del año de contrato de tu casa arrendada, en la tira de 12 (rediseño de Arrendarla, 07-12-2026):
    /// pagado (con ✓, nunca solo color) o por venir (con la inicial del mes).
    /// </summary>
    public sealed class RentMonthView
    {
        public RentMonthView(string label, bool paid)
        {
            Label = label;
            Paid = paid;
        }

        /// <summary>"✓" si está pagado; si no, la inicial del mes ("M").</summary>
        public string Label { get; }

        /// <summary>Si ese mes ya está pagado.</summary>
        public bool Paid { get; }
    }
}
