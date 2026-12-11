using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una forma de responder a la invitación del grupo (D8-E2c-3, pantalla A), como caja de la carta:
    /// su dibujo, su nombre, su precio de hoy, lo que ganas y lo que pierdes (sacado de lo que de
    /// verdad hace la opción).
    /// </summary>
    public sealed class NightOutOptionView
    {
        public NightOutOptionView(int position, string icon, string title, string price, IReadOnlyList<string> gains, IReadOnlyList<string> losses)
        {
            Position = position;
            Icon = icon;
            Title = title;
            Price = price;
            Gains = gains;
            Losses = losses;
        }

        /// <summary>Su lugar entre las opciones del momento (para elegirla).</summary>
        public int Position { get; }

        /// <summary>Su dibujo: 🎉 hasta que cierren, 🚌 un rato, 🛋 quedarte en casa.</summary>
        public string Icon { get; }

        public string Title { get; }

        /// <summary>"$10.000", o "$0" si no cuesta.</summary>
        public string Price { get; }

        public IReadOnlyList<string> Gains { get; }

        public IReadOnlyList<string> Losses { get; }
    }
}
