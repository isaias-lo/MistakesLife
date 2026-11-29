namespace MistakesLife.Unity
{
    /// <summary>
    /// Qué letra usa un texto (docs/diseno-juego.md, "Identidad visual").
    /// </summary>
    public enum Face
    {
        /// <summary>Texto normal, botones y opciones: Source Serif 4, como papel impreso.</summary>
        Body,

        /// <summary>Titulares: Archivo Black, como los de un diario.</summary>
        Title,

        /// <summary>Fechas, horas, montos, boletas y fichas de expediente: IBM Plex Mono.</summary>
        Mono,

        /// <summary>Lo que escribe a mano el jugador (su diario): Gochi Hand.</summary>
        Hand,
    }
}
