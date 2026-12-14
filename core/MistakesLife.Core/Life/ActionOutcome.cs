using System.Collections.Generic;

namespace MistakesLife.Core.Life
{
    /// <summary>Lo que pasó al hacer una acción: si la persona dijo que sí y lo que cambió de verdad.</summary>
    public sealed class ActionOutcome
    {
        public ActionOutcome(bool accepted, IReadOnlyList<ActionChange> changes, bool tired = false)
        {
            Accepted = accepted;
            Changes = changes;
            Tired = tired;
        }

        /// <summary>Si estaba cansado y por eso lo bueno le rindió la mitad (12-12-2026).</summary>
        public bool Tired { get; }

        /// <summary>Si la persona dijo que sí (siempre, si la acción no lo pregunta).</summary>
        public bool Accepted { get; }

        /// <summary>Lo que cambió de verdad, en el orden de "cambia" (o de "si_no_acepta").</summary>
        public IReadOnlyList<ActionChange> Changes { get; }
    }
}
