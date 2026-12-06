using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cuánto del juego está traducido a un idioma, capa por capa (P5). Sirve para el informe de
    /// traducción y para decidir qué idiomas se ofrecen al jugador.
    /// </summary>
    public sealed class TranslationCoverage
    {
        /// <summary>Desde qué parte traducida de cada capa un idioma se ofrece al jugador.</summary>
        public const double ReadyShare = 0.95;

        private TranslationCoverage(string language, IReadOnlyList<LayerCoverage> layers, IReadOnlyList<string> missing)
        {
            Language = language;
            Layers = layers;
            Missing = missing;
        }

        public string Language { get; }

        /// <summary>Una línea por capa, en el orden de <see cref="TextLayers.All"/>.</summary>
        public IReadOnlyList<LayerCoverage> Layers { get; }

        /// <summary>Las claves que faltan, ordenadas.</summary>
        public IReadOnlyList<string> Missing { get; }

        /// <summary>Si el idioma está listo para ofrecerlo: cada capa traducida en al menos <see cref="ReadyShare"/>.</summary>
        public bool Ready => Layers.All(l => l.Share >= ReadyShare);

        public LayerCoverage Layer(TextLayer layer) => Layers.First(l => l.Layer == layer);

        /// <summary>
        /// Mide un idioma general (<c>en</c>, <c>pt</c>) contra el español. Un texto cuenta como
        /// traducido si está en el archivo de ese idioma.
        /// </summary>
        public static TranslationCoverage Measure(ContentDatabase content, string language)
        {
            IReadOnlyDictionary<string, string> source = content.TextsOf(ContentDatabase.BaseLanguage);
            IReadOnlyDictionary<string, string> target = content.TextsOf(language);
            var missing = new List<string>();
            var layers = new List<LayerCoverage>();
            foreach (TextLayer layer in TextLayers.All)
            {
                int keys = 0, translated = 0, words = 0, missingWords = 0;
                foreach (KeyValuePair<string, string> entry in source.Where(e => TextLayers.Of(e.Key) == layer))
                {
                    int count = TextLayers.Words(entry.Value);
                    keys++;
                    words += count;
                    if (language == ContentDatabase.BaseLanguage || target.ContainsKey(entry.Key))
                    {
                        translated++;
                    }
                    else
                    {
                        missingWords += count;
                        missing.Add(entry.Key);
                    }
                }

                layers.Add(new LayerCoverage(layer, keys, translated, words, missingWords));
            }

            missing.Sort(System.StringComparer.Ordinal);
            return new TranslationCoverage(language, layers, missing);
        }
    }
}
