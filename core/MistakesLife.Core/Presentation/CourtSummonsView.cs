namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La citación a la audiencia que llega por correo (D8-E2c-2): el juzgado, el rol, las partes
    /// ("Banco Nacional con Martina Rivera"), el mes de la audiencia (nunca el día), la materia y
    /// su timbre "Citado".
    /// </summary>
    public sealed class CourtSummonsView
    {
        /// <summary>"Juzgado de Policía Local".</summary>
        public string Court { get; internal set; } = string.Empty;

        /// <summary>"Rol R-12-2027".</summary>
        public string Rit { get; internal set; } = string.Empty;

        /// <summary>"Banco Nacional con Martina Rivera".</summary>
        public string Parties { get; internal set; } = string.Empty;

        /// <summary>"Se cita a las partes a audiencia en marzo".</summary>
        public string When { get; internal set; } = string.Empty;

        /// <summary>La materia, con la ley del país.</summary>
        public string Matter { get; internal set; } = string.Empty;

        /// <summary>El timbre: "Citado".</summary>
        public string Stamp { get; internal set; } = string.Empty;
    }
}
