namespace MistakesLife.Core.Presentation
{
    /// <summary>Una opción para repactar (idea 2): cuántos años, la cuota nueva y cuánto pagas de más en total.</summary>
    public sealed class HomeRescheduleOptionView
    {
        public HomeRescheduleOptionView(int years, string label, string installment, string change, bool lower, string extra, string button)
        {
            Years = years;
            Label = label;
            Installment = installment;
            Change = change;
            Lower = lower;
            Extra = extra;
            Button = button;
        }

        public int Years { get; }

        /// <summary>"Mismo plazo" o "+5 años".</summary>
        public string Label { get; }

        /// <summary>La cuota nueva de cada mes.</summary>
        public string Installment { get; }

        /// <summary>"Baja $X al mes" o "Sube $X al mes" frente al dividendo de hoy.</summary>
        public string Change { get; }

        /// <summary>Si la cuota nueva es menor que la de hoy (lo bueno de esa opción).</summary>
        public bool Lower { get; }

        /// <summary>"Pagas $X más en total" (o que no pagas más).</summary>
        public string Extra { get; }

        /// <summary>"Pedir repactar a 5 años más".</summary>
        public string Button { get; }
    }
}
