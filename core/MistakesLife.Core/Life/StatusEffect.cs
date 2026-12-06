namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Lo que un estado le hace a una barra de la vida: cuántos puntos sube o baja el nivel al
    /// que esa barra se acerca mes a mes (ver <see cref="StatusRules"/>).
    /// </summary>
    public sealed class StatusEffect
    {
        public StatusEffect(string bar, int points)
        {
            Bar = bar;
            Points = points;
        }

        /// <summary>La barra que mueve: "felicidad", "salud", "inteligencia", "energia" o "apariencia".</summary>
        public string Bar { get; }

        /// <summary>
        /// Cuánto la mueve, con signo. En la energía, el ánimo y la mente son los puntos exactos
        /// del nivel al que la barra se acerca; en la salud y la apariencia, que se mueven de a un
        /// punto al mes, solo cuenta el signo (ver <see cref="StatusRules.Counted"/>).
        /// </summary>
        public int Points { get; }
    }
}
