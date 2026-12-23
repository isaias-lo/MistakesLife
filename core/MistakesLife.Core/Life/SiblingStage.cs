namespace MistakesLife.Core.Life
{
    /// <summary>
    /// En qué punto está la relación con un hermano o hermanastro (idea 33 de las pantallas de tu familia,
    /// "de rivales a aliados"): compiten, se toleran o son aliados. Sale de lo que sienten los dos (ver
    /// <see cref="SiblingRules.Stage"/>), así que cambia sola con lo que viven juntos.
    /// </summary>
    public enum SiblingStage
    {
        /// <summary>Se toleran: lo de siempre entre hermanos.</summary>
        Tolerate,

        /// <summary>Compiten: hay rencor de por medio.</summary>
        Compete,

        /// <summary>Aliados: se quieren y se tienen confianza; te cubre, te presta, te acompaña.</summary>
        Allies,
    }
}
