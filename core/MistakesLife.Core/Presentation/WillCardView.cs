using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una carta para elegir en tu testamento (boceto B): una persona con su cara, o una fundación.</summary>
    public sealed class WillCardView
    {
        /// <summary>La persona, para su cara; null si es una fundación.</summary>
        public int? PersonId { get; set; }

        /// <summary>La fundación (id), o vacío.</summary>
        public string Foundation { get; set; } = string.Empty;

        /// <summary>"Sofía".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>"Tu hija · 24 años".</summary>
        public string Line { get; set; } = string.Empty;

        /// <summary>Lo que es verdad de su vida, con ▲ (a favor) o ▼ (en contra): solo datos del juego.</summary>
        public List<(string Text, bool Good)> Facts { get; } = new List<(string, bool)>();

        /// <summary>"Recibiría en total".</summary>
        public string TotalLabel { get; set; } = string.Empty;

        /// <summary>Lo que recibiría en total hoy (su parte por ley más esta).</summary>
        public string TotalAmount { get; set; } = string.Empty;

        /// <summary>"Su 25 % por ley más tu cuarta libre." o "No hereda nada por ley: solo esto."</summary>
        public string TotalNote { get; set; } = string.Empty;

        /// <summary>Si es de la familia que hereda por ley (para el grupo de la lista).</summary>
        public bool IsHeir { get; set; }

        /// <summary>"Para Sofía".</summary>
        public string PickLabel { get; set; } = string.Empty;
    }
}
