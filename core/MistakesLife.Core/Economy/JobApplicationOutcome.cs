namespace MistakesLife.Core.Economy
{
    /// <summary>Cómo termina una postulación del portal (se decide al postular y se sabe cuando llega).</summary>
    public enum JobApplicationOutcome
    {
        /// <summary>Te llaman a una entrevista.</summary>
        Call,

        /// <summary>Te avisan por correo que quedaste fuera.</summary>
        Rejected,

        /// <summary>Nunca contestan.</summary>
        Silence,
    }
}
