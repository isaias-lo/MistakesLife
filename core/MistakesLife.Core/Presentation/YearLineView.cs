namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de tu año en cifras: qué es, el dato y si es bueno, malo o ninguno.</summary>
    public sealed class YearLineView
    {
        public YearLineView(string label, string value, int tone)
        {
            Label = label;
            Value = value;
            Tone = tone;
        }

        /// <summary>"Ganaste", "A quién viste más", "Volvió un error".</summary>
        public string Label { get; }

        /// <summary>"$9.240.000", "Camila · 6 momentos juntos".</summary>
        public string Value { get; }

        /// <summary>1 bueno (verde, con su palabra), -1 malo (rojo), 0 tinta de siempre.</summary>
        public int Tone { get; }
    }
}
