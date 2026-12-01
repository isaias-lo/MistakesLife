using System.Collections.Generic;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una de las tres preguntas de la mini entrevista por teléfono (D15-3e): lo que pregunta
    /// quien llama y lo que puede contestar el jugador, con los puntos de cada respuesta. La 3 puede
    /// ser de un ramo que cursó (<see cref="SubjectId"/>): entonces una respuesta es la correcta.
    /// </summary>
    public sealed class JobCallQuestion
    {
        public JobCallQuestion(string askKey, string? subjectId, IReadOnlyList<string> optionKeys, IReadOnlyList<string?> hintKeys, IReadOnlyList<double> points, int? correctPosition, IReadOnlyList<double>? raises = null)
        {
            Raises = raises;
            AskKey = askKey;
            SubjectId = subjectId;
            OptionKeys = optionKeys;
            HintKeys = hintKeys;
            Points = points;
            CorrectPosition = correctPosition;
        }

        /// <summary>La clave de lo que pregunta quien llama.</summary>
        public string AskKey { get; }

        /// <summary>El ramo de donde sale la pregunta (su nombre en lang/), o null.</summary>
        public string? SubjectId { get; }

        /// <summary>Las claves de lo que puede contestar, en el orden en que se ven.</summary>
        public IReadOnlyList<string> OptionKeys { get; }

        /// <summary>La pista corta de cada respuesta (null si no tiene).</summary>
        public IReadOnlyList<string?> HintKeys { get; }

        /// <summary>Cuánto suma cada respuesta (ya con el rasgo y el azar de quien escucha).</summary>
        public IReadOnlyList<double> Points { get; }

        /// <summary>En una pregunta de un ramo, en qué posición está la correcta; si no, null.</summary>
        public int? CorrectPosition { get; }

        /// <summary>D15-3f: en la pretensión de renta, cuánto pide cada respuesta sobre el sueldo del aviso; null en las demás.</summary>
        public IReadOnlyList<double>? Raises { get; }
    }
}
