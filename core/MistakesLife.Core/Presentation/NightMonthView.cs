namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mes en "Tus noches": su inicial, cuántas noches saliste y si fue el de más salidas (▲).</summary>
    public sealed class NightMonthView
    {
        public NightMonthView(string label, int nights, bool most)
        {
            Label = label;
            Nights = nights;
            Most = most;
        }

        /// <summary>La inicial del mes: "M".</summary>
        public string Label { get; }

        public int Nights { get; }

        /// <summary>Si es el mes con más noches (lleva ▲; nunca solo el color).</summary>
        public bool Most { get; }
    }
}
