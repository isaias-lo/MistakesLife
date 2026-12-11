namespace MistakesLife.Core.Presentation
{
    /// <summary>Qué momento de la noche hay que dibujar con su pantalla propia (D8-E2c).</summary>
    public enum NightCardKind
    {
        /// <summary>"¿Cómo vuelves?": las formas de volver como cajas que se comparan.</summary>
        Ride,

        /// <summary>Te robaron el celular: la pantalla se apaga y quedan los pasos (bloquear, denunciar).</summary>
        Theft,

        /// <summary>El seguro del celular responde: el recibo del celular nuevo, cubierto o rechazado.</summary>
        Insurance,

        /// <summary>Lo que hicieron con tu celular, dentro de la app de tu banco, y el reclamo.</summary>
        Fraud,
    }
}
