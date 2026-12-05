namespace MistakesLife.Core.Health
{
    /// <summary>El grado de invalidez que fija el dictamen (D8-3a).</summary>
    public enum DisabilityDegree
    {
        /// <summary>Sin invalidez (todavía sin dictamen, o rechazada).</summary>
        None,

        /// <summary>Invalidez parcial: puedes seguir trabajando con menos carga.</summary>
        Partial,

        /// <summary>Invalidez total.</summary>
        Total,
    }
}
