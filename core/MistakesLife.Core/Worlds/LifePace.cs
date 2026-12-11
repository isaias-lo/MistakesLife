namespace MistakesLife.Core.Worlds
{
    /// <summary>
    /// Las dos formas de vivir (acuerdo con Isaias del 05-12-2026, ver "Dos formas de vivir" en
    /// docs/diseno-juego.md). Las dos viven el mismo mundo con las mismas leyes: solo cambia quién
    /// decide las cosas chicas y cada cuánto se detiene el tiempo.
    /// </summary>
    public enum LifePace
    {
        /// <summary>Vida intensa: semana a semana y mes a mes; el jugador decide casi todo.</summary>
        Intense = 0,

        /// <summary>
        /// Vida ágil: mes a mes y año a año; las decisiones de rutina las toma la costumbre (los
        /// rasgos del personaje y lo que el jugador eligió antes) y solo lo importante detiene el tiempo.
        /// </summary>
        Agile = 1,
    }
}
