using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un grupo de Tiempo libre (Salir, Deporte, Aprender o En casa) con lo que puedes hacer hoy; uno vacío no sale.</summary>
    public sealed class LeisureGroupView
    {
        public LeisureGroupView(string id, string label, IReadOnlyList<LeisureActivityView> activities)
        {
            Id = id;
            Label = label;
            Activities = activities;
        }

        /// <summary>Uno de <see cref="Content.LeisureDefinition.Groups"/>.</summary>
        public string Id { get; }

        public string Label { get; }

        public IReadOnlyList<LeisureActivityView> Activities { get; }
    }
}
