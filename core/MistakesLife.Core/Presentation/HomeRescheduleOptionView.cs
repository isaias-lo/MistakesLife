namespace MistakesLife.Core.Presentation
{
    /// <summary>Una opción para repactar (idea 2): cuántos años, la cuota nueva y cuánto pagas de más en total.</summary>
    public sealed class HomeRescheduleOptionView
    {
        public HomeRescheduleOptionView(int years, string label, string installment, string extra, string button)
        {
            Years = years;
            Label = label;
            Installment = installment;
            Extra = extra;
            Button = button;
        }

        public int Years { get; }

        /// <summary>"Mismo plazo" o "+5 años".</summary>
        public string Label { get; }

        /// <summary>La cuota nueva de cada mes.</summary>
        public string Installment { get; }

        /// <summary>"Pagas $X más en total" (o que no pagas más).</summary>
        public string Extra { get; }

        /// <summary>"Pedir repactar a 5 años más".</summary>
        public string Button { get; }
    }
}
