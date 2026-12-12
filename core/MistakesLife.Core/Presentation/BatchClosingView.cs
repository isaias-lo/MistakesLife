using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La cartola del cierre de la tanda (P4g-2, idea 8 aprobada por Isaias el 11-12-2026): lo que
    /// decidiste tú, lo que ya no corría y lo que hizo tu costumbre, con el timbre "Registrado".
    /// </summary>
    public sealed class BatchClosingView
    {
        public BatchClosingView(string title, string decidedLabel, IReadOnlyList<BatchLineView> decided,
            string expiredLabel, IReadOnlyList<BatchLineView> expired, string expiredNote,
            string habitLabel, int habits, string habitNote, string stamp)
        {
            Title = title;
            DecidedLabel = decidedLabel;
            Decided = decided;
            ExpiredLabel = expiredLabel;
            Expired = expired;
            ExpiredNote = expiredNote;
            HabitLabel = habitLabel;
            Habits = habits;
            HabitNote = habitNote;
            Stamp = stamp;
        }

        /// <summary>"Así quedó tu 2057".</summary>
        public string Title { get; }

        /// <summary>"Lo que decidiste tú".</summary>
        public string DecidedLabel { get; }

        /// <summary>Lo que elegiste en cada momento, en el orden en que lo viviste.</summary>
        public IReadOnlyList<BatchLineView> Decided { get; }

        /// <summary>"Ya no corría".</summary>
        public string ExpiredLabel { get; }

        /// <summary>Los momentos que se cayeron sin pasar nada (vacío si ninguno).</summary>
        public IReadOnlyList<BatchLineView> Expired { get; }

        /// <summary>Por qué se cayeron: ya no se podían vivir.</summary>
        public string ExpiredNote { get; }

        /// <summary>"Por costumbre".</summary>
        public string HabitLabel { get; }

        /// <summary>Cuántas cosas decidió tu costumbre en el período.</summary>
        public int Habits { get; }

        /// <summary>Dónde se ven ("Están en el capítulo, con su cara").</summary>
        public string HabitNote { get; }

        /// <summary>El timbre ("Registrado").</summary>
        public string Stamp { get; }
    }
}
