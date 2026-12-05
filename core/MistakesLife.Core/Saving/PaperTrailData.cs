namespace MistakesLife.Core.Saving
{
    /// <summary>Lo que la carpeta ya anotó, guardado (desde la versión 84 del formato).</summary>
    internal sealed class PaperTrailData
    {
        public bool ContractOpen { get; set; }

        public int? ContractCompany { get; set; }

        public int Degrees { get; set; }

        public string? Lease { get; set; }

        public bool Home { get; set; }

        public string? Disability { get; set; }

        public string? SchoolStage { get; set; }
    }
}
