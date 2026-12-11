namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// En qué va el cobro cuando tu arrendatario no paga (D7b-3b-2, aprobado por Isaias el 08-12-2026).
    /// Ver <see cref="RentTroubleRules"/>.
    /// </summary>
    public enum RentTroubleStage
    {
        /// <summary>Paga al día.</summary>
        None,

        /// <summary>Dejó de pagar y todavía no haces nada.</summary>
        Late,

        /// <summary>Le cobraste por escrito (carta de cobro en Chile, carta documento en Argentina) y no pagó.</summary>
        Demanded,

        /// <summary>Aceptó pagar lo que debe en cuotas (idea 3) y paga cada mes el arriendo más la cuota.</summary>
        Installments,

        /// <summary>Lo demandaste: no paga y el juicio sigue hasta el lanzamiento.</summary>
        Lawsuit,
    }
}
