namespace MistakesLife.Core.Presentation
{
    /// <summary>Una forma de firmar tu testamento (boceto C): ante notario o escribano, o de puño y letra.</summary>
    public sealed class WillFormView
    {
        /// <summary>"notaria", "escribano" u "olografo".</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>"Ante notario".</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Lo que cuesta hoy ("$84.014" o "Gratis").</summary>
        public string Cost { get; set; } = string.Empty;

        /// <summary>Lo que implica, en una línea.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>Si te alcanza la plata.</summary>
        public bool Affordable { get; set; }
    }
}
