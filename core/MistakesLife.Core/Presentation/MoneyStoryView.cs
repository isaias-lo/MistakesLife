using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu plata tiene historia" (herencia F2c-2b, boceto C aprobado por Isaias el 06-12-2026): si a los 18 ya tienes
    /// plata, no es suerte del juego. Cuenta lo que pasó mientras crecías (la separación de tus papás, el testamento,
    /// quién murió, quién lo administró) hasta que pasó a tu cuenta. La usan la ficha de herencia y "Tu infancia en
    /// un minuto" cuando la vida empieza desde los 18.
    /// </summary>
    public sealed class MoneyStoryView
    {
        public string Title { get; set; } = string.Empty;

        /// <summary>"Empiezas con $14.235.000" o "A los 18 tendrás $..." si todavía no los cumples.</summary>
        public string Lead { get; set; } = string.Empty;

        /// <summary>"No es suerte del juego: tiene una historia. Esto pasó mientras crecías."</summary>
        public string Note { get; set; } = string.Empty;

        public List<MoneyStoryLineView> Lines { get; set; } = new List<MoneyStoryLineView>();

        /// <summary>"Tu cuenta al cumplir 18".</summary>
        public string YoursLabel { get; set; } = string.Empty;

        public string Amount { get; set; } = string.Empty;

        /// <summary>"Herencia de tu abuela Rosa. Lo demás de tu vida empieza en cero, como para casi todos."</summary>
        public string Source { get; set; } = string.Empty;

        /// <summary>Si ya cumpliste 18 y la plata es tuya.</summary>
        public bool Delivered { get; set; }

        /// <summary>La herencia más grande de la historia, para abrir su ficha.</summary>
        public int InheritanceIndex { get; set; }
    }
}
