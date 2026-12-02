namespace MistakesLife.Core.Presentation
{
    /// <summary>En qué parte va la entrevista en persona en la oficina (D15-3f).</summary>
    public enum MeetingStage
    {
        /// <summary>Es el día de la cita: ir o faltar.</summary>
        Arriving,

        /// <summary>Estás en la sala: van las tres preguntas.</summary>
        Talking,

        /// <summary>Te ofrecen la pega ahí mismo (o responden a pedir más): aceptar, pensarlo, pedir más o no.</summary>
        Offer,
    }
}
