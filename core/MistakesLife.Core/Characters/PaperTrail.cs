namespace MistakesLife.Core.Characters
{
    /// <summary>
    /// Lo que la carpeta ya anotó (D15-5c), para saber qué papel nuevo corresponde cuando algo
    /// cambia en la vida: el contrato que está vigente, cuántos títulos tenía, el arriendo, la
    /// casa, el dictamen de invalidez y la etapa del colegio. Ver <see cref="Life.PaperSystem"/>.
    /// </summary>
    public sealed class PaperTrail
    {
        /// <summary>Si hay un contrato de trabajo vigente en la carpeta.</summary>
        public bool ContractOpen { get; set; }

        /// <summary>La empresa del contrato vigente (null si no hay o no tiene empresa).</summary>
        public int? ContractCompany { get; set; }

        /// <summary>Cuántos títulos ya tienen su papel.</summary>
        public int Degrees { get; set; }

        /// <summary>El arriendo que ya tiene su contrato ("comuna|vivienda"), o null.</summary>
        public string? Lease { get; set; }

        /// <summary>Si la casa propia ya tiene su escritura en la carpeta.</summary>
        public bool Home { get; set; }

        /// <summary>El último dictamen de invalidez anotado ("Approved", "Rejected"...), o null.</summary>
        public string? Disability { get; set; }

        /// <summary>La etapa del colegio en que iba la última vez, para saber cuándo la terminó.</summary>
        public string? SchoolStage { get; set; }
    }
}
