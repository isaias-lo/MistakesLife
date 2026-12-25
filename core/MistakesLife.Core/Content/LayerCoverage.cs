namespace MistakesLife.Core.Content
{
    /// <summary>Cuánto de una capa de textos está traducido a un idioma.</summary>
    public sealed class LayerCoverage
    {
        public LayerCoverage(TextLayer layer, int keys, int translated, int words, int missingWords)
        {
            Layer = layer;
            Keys = keys;
            Translated = translated;
            Words = words;
            MissingWords = missingWords;
        }

        public TextLayer Layer { get; }

        /// <summary>Textos de la capa en español (el idioma base).</summary>
        public int Keys { get; }

        /// <summary>De esos, cuántos tienen traducción.</summary>
        public int Translated { get; }

        /// <summary>Palabras de la capa en español.</summary>
        public int Words { get; }

        /// <summary>Palabras en español que faltan por traducir.</summary>
        public int MissingWords { get; }

        /// <summary>De 0 a 1: la parte de los textos que ya está traducida (1 si la capa no tiene textos).</summary>
        public double Share => Keys == 0 ? 1 : (double)Translated / Keys;
    }
}
