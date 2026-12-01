namespace MistakesLife.Core.Health
{
    /// <summary>En qué va el trámite de una licencia médica (D8-2a).</summary>
    public enum SickLeaveStatus
    {
        /// <summary>La recibió el empleador y la revisa la COMPIN o la isapre.</summary>
        Pending,

        /// <summary>Autorizada: se paga el subsidio (si le corresponde).</summary>
        Approved,

        /// <summary>Rechazada: todavía puede reclamar dentro del plazo.</summary>
        Rejected,

        /// <summary>Reclamó a la COMPIN y espera la respuesta.</summary>
        Appealed,

        /// <summary>Rechazada para siempre: no reclamó a tiempo o perdió el reclamo.</summary>
        FinalRejected,

        /// <summary>Sin trámite: trabajo informal, o no tiene los meses cotizados. Descansa, pero nadie le paga esos días.</summary>
        NoCoverage,
    }
}
