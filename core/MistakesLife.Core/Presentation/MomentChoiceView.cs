using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una respuesta de la carta de un momento (regla de Isaias del 11-12-2026: toda decisión es una
    /// carta al centro, como la invitación del grupo). Su dibujo, su nombre corto, su precio y lo que
    /// te cambia, leído de lo que de verdad hace la opción.
    /// </summary>
    public sealed class MomentChoiceView
    {
        public MomentChoiceView(int position, string icon, string title, string price, IReadOnlyList<string> gains, IReadOnlyList<string> losses)
        {
            Position = position;
            Icon = icon;
            Title = title;
            Price = price;
            Gains = gains;
            Losses = losses;
        }

        /// <summary>Su posición entre las opciones del momento (lo que se pasa a Choose).</summary>
        public int Position { get; }

        /// <summary>El emoji de la opción ("icono" en el paquete), o vacío si no tiene.</summary>
        public string Icon { get; }

        /// <summary>El nombre corto de la respuesta ("Hasta que cierren").</summary>
        public string Title { get; }

        /// <summary>El texto entero de la opción, si es distinto del nombre corto; si no, vacío.</summary>
        public string Detail { get; internal set; } = string.Empty;

        /// <summary>Lo que pagas ("$19.270"), o vacío si no cuesta plata.</summary>
        public string Price { get; }

        /// <summary>
        /// Lo que gasta de tiempo libre (hilo "Rehacer el tiempo libre"): vacío mientras ese hilo no lo
        /// llene. La carta lo dibuja al lado del precio solo si trae algo.
        /// </summary>
        public string FreeTime { get; internal set; } = string.Empty;

        /// <summary>Lo que ganas (✓ en la pantalla).</summary>
        public IReadOnlyList<string> Gains { get; }

        /// <summary>Lo que pierdes (▲ en la pantalla).</summary>
        public IReadOnlyList<string> Losses { get; }

        /// <summary>Quién lo va a notar si eliges esto ("Lo nota Diego"), o vacío.</summary>
        public string NoticedBy { get; internal set; } = string.Empty;

        /// <summary>Si es la que te recomienda el juego (el jugador elige lo que quiera).</summary>
        public bool Recommended { get; internal set; }

        /// <summary>Si corre contra el tiempo: la pantalla la marca con la palabra "urgente".</summary>
        public bool Urgent { get; internal set; }

        /// <summary>Si es la que elegiste antes de volver al pasado (la intuición).</summary>
        public bool Intuition { get; internal set; }

        /// <summary>
        /// Si puede salir mal, la frase que lo dice ("Puede salir con errores"), o vacío (idea 16,
        /// aprobada por Isaias el 13-12-2026: el resultado con riesgo). Sale de las reglas de verdad
        /// de la opción, nunca de una probabilidad inventada. Después, "Lo que pasó" dice cómo salió.
        /// </summary>
        public string Risk { get; internal set; } = string.Empty;

        /// <summary>
        /// Las fichas que dependen de cómo salga la tarea ("Si te resulta, sale bien igual"): ya van
        /// dentro de <see cref="Gains"/> y <see cref="Losses"/>; cuando se sabe cómo salió, "Lo que
        /// pasó" las cambia por el resultado.
        /// </summary>
        public IReadOnlyList<string> Pending { get; internal set; } = new List<string>();

        /// <summary>Si al elegirla se abren las tres preguntas de la tarea (D5b2).</summary>
        public bool Quiz { get; internal set; }
    }
}
