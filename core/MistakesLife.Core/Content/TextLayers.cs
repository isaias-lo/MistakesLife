using System;

namespace MistakesLife.Core.Content
{
    /// <summary>A qué capa de traducción pertenece cada clave de texto.</summary>
    public static class TextLayers
    {
        /// <summary>Las tres capas, en el orden en que se traducen.</summary>
        public static readonly TextLayer[] All = { TextLayer.Screens, TextLayer.Life, TextLayer.Questions };

        public static TextLayer Of(string key)
        {
            if (key.StartsWith("ui.", StringComparison.Ordinal))
            {
                return TextLayer.Screens;
            }

            if (key.StartsWith("pregunta.", StringComparison.Ordinal) || key.StartsWith("tema.", StringComparison.Ordinal))
            {
                return TextLayer.Questions;
            }

            return TextLayer.Life;
        }

        /// <summary>El nombre de la capa en los informes y en la herramienta de traducción.</summary>
        public static string Name(TextLayer layer) => layer switch
        {
            TextLayer.Screens => "pantallas",
            TextLayer.Questions => "preguntas",
            _ => "vida",
        };

        /// <summary>La capa por su nombre (<c>pantallas</c>, <c>vida</c>, <c>preguntas</c>), o null si no existe.</summary>
        public static TextLayer? Parse(string name)
        {
            foreach (TextLayer layer in All)
            {
                if (Name(layer) == name)
                {
                    return layer;
                }
            }

            return null;
        }

        /// <summary>Cuántas palabras tiene un texto (sin contar los huecos ni los signos sueltos).</summary>
        public static int Words(string text)
        {
            int words = 0;
            foreach ((string part, bool hole) in TextHoles.Split(text))
            {
                if (!hole)
                {
                    foreach (string word in part.Split(new[] { ' ', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        // "¿", "—" o el punto que queda después de un hueco no son palabras.
                        foreach (char c in word)
                        {
                            if (char.IsLetterOrDigit(c))
                            {
                                words++;
                                break;
                            }
                        }
                    }
                }
            }

            return words;
        }
    }
}
