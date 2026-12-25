using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// El idioma de prueba "estirado" (P5): cada texto en español con acentos en todas sus vocales,
    /// un 30 % más largo y entre corchetes. No es para jugar: en las capturas muestra si una pantalla
    /// corta un texto largo (el portugués suele ser más largo que el español), si queda un texto
    /// escrito en el código (se ve sin corchetes) o si falta una clave.
    /// </summary>
    public static class StretchedLanguage
    {
        /// <summary>El código del idioma estirado (un código reservado para pruebas, no un idioma real).</summary>
        public const string Code = "qps";

        private const string Filler = "~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~";

        /// <summary>Arma el idioma estirado desde el español y lo agrega al contenido.</summary>
        public static void AddTo(ContentDatabase content) =>
            content.AddTexts(Code, content.TextsOf(ContentDatabase.BaseLanguage)
                .Select(e => new KeyValuePair<string, string>(e.Key, Stretch(e.Value)))
                .ToList());

        /// <summary>El texto estirado: mismos huecos, vocales con acento, 30 % más largo.</summary>
        public static string Stretch(string text)
        {
            var result = new StringBuilder("[");
            int letters = 0;
            foreach ((string part, bool hole) in TextHoles.Split(text))
            {
                if (hole)
                {
                    result.Append(part);
                    continue;
                }

                foreach (char c in part)
                {
                    result.Append(Accent(c));
                    letters++;
                }
            }

            int extra = (letters * 3 + 9) / 10;
            if (extra > 0)
            {
                result.Append(Filler, 0, System.Math.Min(extra, Filler.Length));
            }

            return result.Append(']').ToString();
        }

        private static char Accent(char c) => c switch
        {
            'a' => 'â',
            'e' => 'ê',
            'i' => 'î',
            'o' => 'ô',
            'u' => 'û',
            'A' => 'Â',
            'E' => 'Ê',
            'I' => 'Î',
            'O' => 'Ô',
            'U' => 'Û',
            _ => c,
        };
    }
}
