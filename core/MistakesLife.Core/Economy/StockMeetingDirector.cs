namespace MistakesLife.Core.Economy
{
    /// <summary>A quién le diste tus votos para el directorio en una junta de accionistas.</summary>
    public enum StockMeetingDirector
    {
        /// <summary>No votaste.</summary>
        None,

        /// <summary>Todos a la persona independiente (voto acumulativo).</summary>
        Independent,

        /// <summary>A la lista del controlador.</summary>
        Controller,
    }
}
