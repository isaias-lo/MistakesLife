namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cuánto pagas del estado de cuenta (el banco por dentro, 26-12-2026): todo o el mínimo, cada uno con lo
    /// que ganas y lo que pierdes con lo que llevas hoy, y cuánto demorarías pagando siempre el mínimo.
    /// </summary>
    public sealed class CardPayView
    {
        /// <summary>"$320.000": lo que llegaría en el próximo estado de cuenta (vacío si no debes nada).</summary>
        public string DueLabel { get; set; } = string.Empty;

        /// <summary>"$20.000": el mínimo de ese estado de cuenta (vacío si no debes nada).</summary>
        public string MinimumLabel { get; set; } = string.Empty;

        /// <summary>Si pagas todo: "Cero interés".</summary>
        public string FullGain { get; set; } = string.Empty;

        /// <summary>Si pagas todo: "Te quedan $3.265.882", o que no te alcanza.</summary>
        public string FullLoss { get; set; } = string.Empty;

        /// <summary>Si pagas el mínimo: "Te quedan $3.565.882".</summary>
        public string MinimumGain { get; set; } = string.Empty;

        /// <summary>Si pagas el mínimo: "Quedas debiendo $300.000 al 40 % al año".</summary>
        public string MinimumLoss { get; set; } = string.Empty;

        /// <summary>"Si pagas siempre el mínimo y no la usas más, terminas en 22 meses y pagas $433.000 por lo mismo." (o vacío).</summary>
        public string Projection { get; set; } = string.Empty;
    }
}
