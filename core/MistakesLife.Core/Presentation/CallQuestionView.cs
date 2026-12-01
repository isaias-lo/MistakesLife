using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La pregunta que va de la mini entrevista por teléfono (D15-3e).</summary>
    public sealed class CallQuestionView
    {
        public CallQuestionView(string header, string ask, string? remembered, IReadOnlyList<CallAnswerView> answers)
        {
            Header = header;
            Ask = ask;
            Remembered = remembered;
            Answers = answers;
        }

        /// <summary>"PREGUNTA 2 DE 3" (y el ramo, si sale de uno).</summary>
        public string Header { get; }

        /// <summary>Lo que pregunta quien llama.</summary>
        public string Ask { get; }

        /// <summary>Si dominaba el ramo: el aviso de que descartó una alternativa; si no, null.</summary>
        public string? Remembered { get; }

        public IReadOnlyList<CallAnswerView> Answers { get; }
    }
}
