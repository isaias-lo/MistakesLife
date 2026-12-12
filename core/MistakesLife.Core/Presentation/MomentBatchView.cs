using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La hoja "Tu año en N momentos" (P4g-2, boceto 1A e idea 1 de With Life, aprobados por Isaias el
    /// 11-12-2026): antes de vivirlos, todos los momentos que se juntaron en el período, el clave
    /// primero, y cuántas cosas decidió tu costumbre.
    /// </summary>
    public sealed class MomentBatchView
    {
        public MomentBatchView(string kicker, string title, IReadOnlyList<BatchMomentView> moments, string keyStamp, string? habitNote, string button)
        {
            Kicker = kicker;
            Title = title;
            Moments = moments;
            KeyStamp = keyStamp;
            HabitNote = habitNote;
            Button = button;
        }

        /// <summary>Lo que pasó ("Pasó un año").</summary>
        public string Kicker { get; }

        /// <summary>"4 momentos de tu año esperan tu decisión".</summary>
        public string Title { get; }

        /// <summary>Los momentos, en el orden en que se viven.</summary>
        public IReadOnlyList<BatchMomentView> Moments { get; }

        /// <summary>El timbre del momento clave ("Clave · va primero").</summary>
        public string KeyStamp { get; }

        /// <summary>Lo que decidió tu costumbre en el período; null si no decidió nada.</summary>
        public string? HabitNote { get; }

        /// <summary>El botón para empezar ("Vivirlos, uno a la vez").</summary>
        public string Button { get; }
    }
}
