namespace MistakesLife.Core.Health
{
    /// <summary>En qué va el trámite de la pensión de invalidez (D8-3a).</summary>
    public enum DisabilityStatus
    {
        /// <summary>Tu médico te dijo que corresponde pedirla; todavía no decides.</summary>
        Proposed,

        /// <summary>No la pediste: volviste a trabajar con la secuela.</summary>
        Declined,

        /// <summary>La pediste en la AFP; esperas la citación de la comisión médica.</summary>
        Applied,

        /// <summary>Ya te evaluó la comisión; esperas el dictamen.</summary>
        Evaluated,

        /// <summary>Aprobada: recibes la pensión.</summary>
        Approved,

        /// <summary>Rechazada; todavía puedes reclamar.</summary>
        Rejected,

        /// <summary>Reclamaste a la Comisión Médica Central; esperas la respuesta.</summary>
        Appealed,

        /// <summary>Rechazada sin vuelta.</summary>
        FinalRejected,
    }
}
