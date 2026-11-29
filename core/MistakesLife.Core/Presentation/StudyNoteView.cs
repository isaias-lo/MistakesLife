namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que anotaste en el cuaderno por una pregunta de la tarde de estudio (D15-3b): la
    /// pregunta, lo que respondiste y, si te equivocaste, la respuesta correcta.
    /// </summary>
    public sealed class StudyNoteView
    {
        public StudyNoteView(string question, string chosen, string correct, bool isCorrect)
        {
            Question = question;
            Chosen = chosen;
            Correct = correct;
            IsCorrect = isCorrect;
        }

        /// <summary>"¿Cuánto es 1/2 + 1/4?".</summary>
        public string Question { get; }

        /// <summary>La alternativa que eligió.</summary>
        public string Chosen { get; }

        /// <summary>La alternativa correcta (igual a <see cref="Chosen"/> si acertó).</summary>
        public string Correct { get; }

        /// <summary>Si acertó.</summary>
        public bool IsCorrect { get; }
    }
}
