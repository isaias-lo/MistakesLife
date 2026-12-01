using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La mini entrevista de una llamada que el jugador contestó (D15-3e): tres preguntas que salen
    /// de su vida y lo que fue respondiendo. Vive con el tiempo parado, mientras dura la llamada.
    /// </summary>
    public sealed class JobCallInterview
    {
        public JobCallInterview(IReadOnlyList<JobCallQuestion> questions)
        {
            Questions = questions;
        }

        public IReadOnlyList<JobCallQuestion> Questions { get; }

        /// <summary>La posición que eligió en cada pregunta ya respondida.</summary>
        public List<int> Answers { get; } = new List<int>();

        /// <summary>La pregunta que va, o null si ya respondió todas.</summary>
        public JobCallQuestion? Current => Answers.Count < Questions.Count ? Questions[Answers.Count] : null;

        /// <summary>Si ya respondió las tres.</summary>
        public bool Finished => Current == null;

        /// <summary>Los puntos de lo que respondió (las que no respondió no suman).</summary>
        public double Points => Answers.Select((a, i) => Questions[i].Points[a]).Sum();
    }
}
