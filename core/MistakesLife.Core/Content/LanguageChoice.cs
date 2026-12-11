using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Qué idioma ve el jugador (P5). Es del jugador, no de la partida: se guarda en el celular.
    /// La primera vez se usa el idioma del celular si está listo; si no, español. El país de la vida
    /// solo elige la variante (<c>es</c> → <c>es-CL</c>), ver <see cref="ContentDatabase.LanguageFor"/>.
    /// </summary>
    public static class LanguageChoice
    {
        /// <summary>
        /// Los idiomas que se ofrecen en Configuración: el español siempre, y los demás idiomas
        /// generales con cada capa traducida en al menos el 95 % (así uno a medias no se ve roto).
        /// </summary>
        public static IReadOnlyList<string> Ready(ContentDatabase content) =>
            new[] { ContentDatabase.BaseLanguage }
                .Concat(content.Languages
                    .Where(l => l != ContentDatabase.BaseLanguage && l != StretchedLanguage.Code && ContentDatabase.GeneralLanguage(l) == l)
                    .Where(l => TranslationCoverage.Measure(content, l).Ready))
                .ToList();

        /// <summary>
        /// El idioma del jugador: el que eligió (si sigue listo), si no el del celular (si está listo),
        /// si no español. <paramref name="device"/> puede venir con región (<c>pt-BR</c>, <c>en_US</c>).
        /// El idioma estirado de prueba solo se usa si se eligió a mano.
        /// </summary>
        public static string Choose(ContentDatabase content, string? saved, string? device)
        {
            IReadOnlyList<string> ready = Ready(content);
            if (saved == StretchedLanguage.Code && content.Languages.Contains(StretchedLanguage.Code))
            {
                return saved;
            }

            foreach (string? wanted in new[] { saved, device })
            {
                if (string.IsNullOrWhiteSpace(wanted))
                {
                    continue;
                }

                string general = ContentDatabase.GeneralLanguage(wanted!.Replace('_', '-')).ToLowerInvariant();
                if (ready.Contains(general))
                {
                    return general;
                }
            }

            return ContentDatabase.BaseLanguage;
        }
    }
}
