using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu pieza" en el expediente de la invalidez (D8-3b parte 3, boceto A): la pieza antes y ahora
    /// (idea 15), las ayudas que sirven para tu secuela y las fichas de lo que puedes y no puedes
    /// hacer (ideas 9 y 17).
    /// </summary>
    public sealed class DisabilityHomeView
    {
        public DisabilityHomeView(string title, string sequel, IReadOnlyList<DisabilityAidRowView> aids, IReadOnlyList<DisabilityChipView> chips,
            string chipsNote, bool changed)
        {
            Title = title;
            Sequel = sequel;
            Aids = aids;
            Chips = chips;
            ChipsNote = chipsNote;
            Changed = changed;
        }

        public string Title { get; }

        /// <summary>"Movilidad reducida".</summary>
        public string Sequel { get; }

        public IReadOnlyList<DisabilityAidRowView> Aids { get; }

        public IReadOnlyList<DisabilityChipView> Chips { get; }

        /// <summary>Qué quiere decir ↺, si hay alguna ficha así; si no, vacío.</summary>
        public string ChipsNote { get; }

        /// <summary>Si la pieza ya cambió (tiene alguna ayuda): entonces se muestra el antes y ahora.</summary>
        public bool Changed { get; }
    }
}
