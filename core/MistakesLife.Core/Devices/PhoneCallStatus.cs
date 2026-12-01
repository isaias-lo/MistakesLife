namespace MistakesLife.Core.Devices
{
    /// <summary>Cómo quedó una llamada en el historial de la app Llamadas (D15-3e).</summary>
    public enum PhoneCallStatus
    {
        /// <summary>Te llamaron y contestaste.</summary>
        Answered,

        /// <summary>Te llamaron y no contestaste (cortaste): te dejaron un mensaje.</summary>
        Missed,

        /// <summary>Tú devolviste una llamada perdida.</summary>
        Returned,
    }
}
