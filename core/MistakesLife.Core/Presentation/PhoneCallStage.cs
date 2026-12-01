namespace MistakesLife.Core.Presentation
{
    /// <summary>En qué parte va una llamada de una empresa (D15-3e).</summary>
    public enum PhoneCallStage
    {
        /// <summary>Suena el celular: contestar o cortar.</summary>
        Ringing,

        /// <summary>Contestaste: van las tres preguntas.</summary>
        Talking,

        /// <summary>Te ofrecen la pega (o responden a pedir más sueldo): aceptar, pedir más o no.</summary>
        Offer,
    }
}
