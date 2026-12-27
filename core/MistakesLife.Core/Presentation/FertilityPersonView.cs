using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una de las dos personas que buscan un hijo (D8-5c, idea 81: los dos en la ficha), con lo que dijeron sus exámenes.</summary>
    public sealed class FertilityPersonView
    {
        public FertilityPersonView(int personId, string name, string line, IReadOnlyList<ConsultCauseView> causes)
        {
            PersonId = personId;
            Name = name;
            Line = line;
            Causes = causes;
        }

        public int PersonId { get; }

        public string Name { get; }

        /// <summary>"36 años · lleva el embarazo".</summary>
        public string Line { get; }

        /// <summary>Lo que pesa (▲) y lo que está bien (✓), con palabras.</summary>
        public IReadOnlyList<ConsultCauseView> Causes { get; }
    }
}
