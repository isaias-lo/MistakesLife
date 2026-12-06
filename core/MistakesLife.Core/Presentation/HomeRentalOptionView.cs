namespace MistakesLife.Core.Presentation
{
    /// <summary>Una opción al publicar tu casa (D7b-3b): un precio, una garantía o el corredor.</summary>
    public sealed class HomeRentalOptionView
    {
        public HomeRentalOptionView(int value, string label, string detail)
        {
            Value = value;
            Label = label;
            Detail = detail;
        }

        /// <summary>Lo que se le pasa al presentador al elegirla (la posición del precio o los meses de garantía).</summary>
        public int Value { get; }

        /// <summary>"$580.000" o "1 mes".</summary>
        public string Label { get; }

        /// <summary>"El precio de tu comuna · llegan unos 3 postulantes".</summary>
        public string Detail { get; }
    }
}
