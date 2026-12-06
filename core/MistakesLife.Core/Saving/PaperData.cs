namespace MistakesLife.Core.Saving
{
    /// <summary>Un papel de la carpeta guardado (desde la versión 86 del formato).</summary>
    internal sealed class PaperData
    {
        public string Kind { get; set; } = string.Empty;

        public int? Week { get; set; }

        public string? Subject { get; set; }

        public string? Issuer { get; set; }

        public int Number { get; set; }
    }
}
