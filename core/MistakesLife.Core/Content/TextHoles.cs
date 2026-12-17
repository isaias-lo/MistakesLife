using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Los huecos de un texto: las partes entre llaves que el juego llena (<c>{0}</c>, <c>{persona}</c>).
    /// Una traducción tiene que conservarlos todos, aunque cambie su orden en la frase.
    /// </summary>
    public static class TextHoles
    {
        private static readonly Regex Hole = new Regex(@"\{[^{}]+\}", RegexOptions.CultureInvariant);

        /// <summary>Los huecos distintos del texto, ordenados (para comparar dos idiomas).</summary>
        public static IReadOnlyList<string> Of(string text) =>
            Hole.Matches(text).Cast<Match>().Select(m => m.Value).Distinct().OrderBy(h => h, System.StringComparer.Ordinal).ToList();

        /// <summary>Parte un texto en trozos: los huecos quedan como trozos propios, para no tocarlos.</summary>
        public static IEnumerable<(string Part, bool IsHole)> Split(string text)
        {
            int position = 0;
            foreach (Match match in Hole.Matches(text))
            {
                if (match.Index > position)
                {
                    yield return (text.Substring(position, match.Index - position), false);
                }

                yield return (match.Value, true);
                position = match.Index + match.Length;
            }

            if (position < text.Length)
            {
                yield return (text.Substring(position), false);
            }
        }
    }
}
