namespace MistakesLife.Core.Devices
{
    /// <summary>Una línea de la conversación de un match de Flechazo: quién la escribió y la clave de su texto.</summary>
    public sealed class FlechazoLine
    {
        public FlechazoLine(bool mine, string textKey)
        {
            Mine = mine;
            TextKey = textKey;
        }

        /// <summary>Si la escribió el jugador.</summary>
        public bool Mine { get; }

        /// <summary>La clave del texto (en lang/flechazo).</summary>
        public string TextKey { get; }
    }
}
