namespace MistakesLife.Core.Economy
{
    /// <summary>En qué va la compra de una casa (D7b-1b).</summary>
    public enum HomePurchaseStage
    {
        /// <summary>Agendó la visita con el corredor y todavía no va.</summary>
        VisitScheduled,

        /// <summary>Fue a verla y no decidió (o el dueño no aceptó su oferta).</summary>
        Visited,

        /// <summary>Ofreció menos y espera la respuesta del dueño.</summary>
        OfferSent,

        /// <summary>Se la quiere quedar, al precio publicado o al que aceptó el dueño.</summary>
        Chosen,
    }
}
