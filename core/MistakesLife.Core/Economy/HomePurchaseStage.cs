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

        /// <summary>
        /// Ya sabe cómo la paga (D7b-1c): al contado o con el crédito que le preaprobó un banco. Lo que
        /// sigue son los papeles y la firma en la notaría (D7b-2).
        /// </summary>
        Financed,

        /// <summary>
        /// Los papeles están listos (D7b-2): firmó la promesa, el banco tasó y los títulos están limpios.
        /// Lo que sigue es juntar la plata y firmar la escritura en la notaría.
        /// </summary>
        ReadyToSign,

        /// <summary>Firmó la escritura en la notaría (D7b-2a-2): espera que el Conservador la inscriba.</summary>
        Signed,

        /// <summary>
        /// La casa quedó inscrita a su nombre (D7b-2a-2): es suya. Lo que sigue son las llaves y la
        /// mudanza (D7b-2a-3).
        /// </summary>
        Registered,
    }
}
