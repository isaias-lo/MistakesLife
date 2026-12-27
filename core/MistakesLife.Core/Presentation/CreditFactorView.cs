namespace MistakesLife.Core.Presentation
{
    /// <summary>Una de las cosas que mueven tu puntaje: qué es, cómo va en tu vida y hacia dónde lo empuja.</summary>
    public sealed class CreditFactorView
    {
        /// <summary>Lo empuja hacia arriba.</summary>
        public const string Up = "sube";

        /// <summary>No lo mueve (está dentro de lo normal).</summary>
        public const string Even = "igual";

        /// <summary>Lo empuja hacia abajo.</summary>
        public const string Down = "baja";

        /// <summary>Está bien (por ejemplo, no estás en el registro de morosos).</summary>
        public const string Fine = "bien";

        public CreditFactorView(string title, string detail, string trend)
        {
            Title = title;
            Detail = detail;
            Trend = trend;
        }

        /// <summary>"Pagas a tiempo".</summary>
        public string Title { get; }

        /// <summary>"14 meses seguidos sin atraso".</summary>
        public string Detail { get; }

        /// <summary><see cref="Up"/>, <see cref="Even"/>, <see cref="Down"/> o <see cref="Fine"/>.</summary>
        public string Trend { get; }

        /// <summary>Cuántos puntos suma ("+6 al mes"); vacío si no tiene un número fijo o ya sumó todo lo que podía.</summary>
        public string PointsLabel { get; set; } = string.Empty;
    }
}
