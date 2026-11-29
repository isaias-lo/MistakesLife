namespace MistakesLife.Unity
{
    /// <summary>
    /// De qué color va el valor de la derecha de una fila (<see cref="Pieces.Row"/>).
    /// El color nunca va solo: el valor siempre lleva su signo o su palabra (+ / −, "debes").
    /// </summary>
    public enum RowTone
    {
        /// <summary>Tinta de siempre.</summary>
        Normal,

        /// <summary>Verde billete: lo que ganas (plata que entra, algo que mejora).</summary>
        Good,

        /// <summary>Rojo de imprenta: lo que sale mal (plata que sale, algo que empeora).</summary>
        Bad,
    }
}
