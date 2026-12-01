namespace MistakesLife.Core.Economy
{
    /// <summary>Cómo terminó (o en qué quedó) una llamada de una empresa (D15-3e).</summary>
    public enum JobCallOutcome
    {
        /// <summary>Te ofrecen la pega: sigue la oferta en la misma llamada.</summary>
        Offer,

        /// <summary>Siguen con otros perfiles (también llega por correo).</summary>
        Rejected,

        /// <summary>Quedaste contratado (aceptaste, o tenías una regla propia para las ofertas).</summary>
        Hired,

        /// <summary>Dijiste que no a la oferta.</summary>
        Declined,

        /// <summary>Pediste más sueldo y retiraron la oferta (también llega por correo).</summary>
        Withdrawn,

        /// <summary>D15-3f: la llamada salió bien y te citan a una entrevista en persona en la oficina.</summary>
        Meeting,
    }
}
