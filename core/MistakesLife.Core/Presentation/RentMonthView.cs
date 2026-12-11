namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un mes del año de contrato de tu casa arrendada, en la tira de 12 (rediseño de Arrendarla, 07-12-2026):
    /// pagado (con ✓, nunca solo color), atrasado (con !) o por venir (con la inicial del mes).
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

        /// <summary>Si ese mes ya pasó y no te pagó (D7b-3b-2): la tira lo marca con "!", nunca solo con color.</summary>
        public bool Late { get; set; }
    }
}
