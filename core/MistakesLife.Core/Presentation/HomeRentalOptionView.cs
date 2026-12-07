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

        /// <summary>Lo que va en el paso de precio, arriba del número ("−5 %", "Zona", "+10 %").</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>"4 postulan": cuántos escriben con ese precio.</summary>
        public string Count { get; set; } = string.Empty;

        /// <summary>Dónde cae ese precio en la franja de lo que se arrienda en tu comuna (0 a 1; idea 1).</summary>
        public double Position { get; set; }

        /// <summary>Con ese precio: "Te quedan al mes" o "Te faltan al mes" después del dividendo (vacío sin dividendo).</summary>
        public string BalanceTitle { get; set; } = string.Empty;

        /// <summary>Con ese precio: "+$68.000" o "−$40.000".</summary>
        public string Balance { get; set; } = string.Empty;

        /// <summary>Si con ese precio te sobra.</summary>
        public bool BalanceGood { get; set; } = true;

        /// <summary>Qué tan llena va la barra del arriendo con ese precio (0 a 1).</summary>
        public double InShare { get; set; } = 1;

        /// <summary>Qué tan llena va la barra de tu dividendo con ese precio (0 a 1).</summary>
        public double OutShare { get; set; }

        /// <summary>Lo que te rinde al año con ese precio: "5,1 %".</summary>
        public string Yield { get; set; } = string.Empty;

        /// <summary>Si con ese precio rinde más que el depósito a plazo.</summary>
        public bool YieldBetter { get; set; }
    }
}
