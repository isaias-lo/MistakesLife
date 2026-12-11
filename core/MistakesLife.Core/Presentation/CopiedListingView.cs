namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El aviso falso que copió tus fotos (D7b-3b-2, idea 10): "Avisos parecidos al tuyo" en Mi Techo o
    /// Mudate, tu aviso y el falso lado a lado, con timbre "NO ES TUYO", y lo que puedes hacer.
    /// </summary>
    public sealed class CopiedListingView
    {
        public string Title { get; set; } = string.Empty;

        /// <summary>El timbre sobre el aviso falso ("NO ES TUYO").</summary>
        public string Stamp { get; set; } = string.Empty;

        /// <summary>Lo que dice el aviso falso (tu casa, tu comuna) y quién lo publicó.</summary>
        public string FakeLine { get; set; } = string.Empty;

        public string FakeBy { get; set; } = string.Empty;

        public string MineTitle { get; set; } = string.Empty;

        public string Mine { get; set; } = string.Empty;

        public string FakeTitle { get; set; } = string.Empty;

        public string Fake { get; set; } = string.Empty;

        /// <summary>Qué tan bajo es el falso, de 0 a 1 frente al tuyo (para las cajas que se comparan).</summary>
        public double FakeShare { get; set; }

        public string Note { get; set; } = string.Empty;

        /// <summary>Quien cayó (nombre), su mensaje y cuándo, o vacío si nadie cayó.</summary>
        public string VictimName { get; set; } = string.Empty;

        public string VictimMessage { get; set; } = string.Empty;

        public string VictimWhen { get; set; } = string.Empty;

        /// <summary>Si el aviso falso sigue arriba: se puede avisar a la app.</summary>
        public bool CanTakeDown { get; set; }

        public string TakeDownLabel { get; set; } = string.Empty;

        /// <summary>Si puede poner la denuncia (alguien cayó y no la ha puesto).</summary>
        public bool CanReport { get; set; }

        public string ReportLabel { get; set; } = string.Empty;
    }
}
