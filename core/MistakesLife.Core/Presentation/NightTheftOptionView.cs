using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que puedes hacer después de que te roban el celular (D8-E2c, idea 49): cada opción con
    /// sus fichas (bloquear todo, poner la denuncia) marcadas ✓ o ✕.
    /// </summary>
    public sealed class NightTheftOptionView
    {
        public NightTheftOptionView(int position, string text, IReadOnlyList<CareChipView> steps)
        {
            Position = position;
            Text = text;
            Steps = steps;
        }

        /// <summary>Su posición en las opciones del momento.</summary>
        public int Position { get; }

        /// <summary>El texto de la opción.</summary>
        public string Text { get; }

        /// <summary>Bloquear todo y poner la denuncia, cada una hecha (✓) o no (✕).</summary>
        public IReadOnlyList<CareChipView> Steps { get; }
    }
}
