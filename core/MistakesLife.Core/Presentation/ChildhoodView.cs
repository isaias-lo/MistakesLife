using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tus 17 años" (Desde los 18; rediseño aprobado por Isaias el 27-12-2026): lo que el simulador vivió
    /// por ti, en pocos momentos que se ven de a uno, y el carnet con que llegas al último año del colegio.
    /// </summary>
    public sealed class ChildhoodView
    {
        public ChildhoodView(IReadOnlyList<ChildhoodStepView> steps, ChildhoodCarnetView carnet, bool alive)
        {
            Steps = steps;
            Carnet = carnet;
            Alive = alive;
        }

        /// <summary>Los momentos que más marcaron tu infancia, del nacimiento hasta hoy (a lo más seis).</summary>
        public IReadOnlyList<ChildhoodStepView> Steps { get; }

        /// <summary>Con qué llegas al último año del colegio.</summary>
        public ChildhoodCarnetView Carnet { get; }

        /// <summary>Si sigues vivo (una infancia también puede terminar antes).</summary>
        public bool Alive { get; }
    }
}
