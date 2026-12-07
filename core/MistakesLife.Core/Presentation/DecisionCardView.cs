using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una decisión chica del mes como carta (D15-7, ideas 17 y 32): quién te pregunta, qué, sus dos
    /// opciones (izquierda y derecha) y los puntos al pie con lo que toca, sin decir si sube o baja.
    /// </summary>
    public sealed class DecisionCardView
    {
        public DecisionCardView(EventView moment, string when, IReadOnlyList<string> touchIds, IReadOnlyList<string> touches, MomentSceneView? scene)
        {
            Moment = moment;
            When = when;
            TouchIds = touchIds;
            Touches = touches;
            Scene = scene;
        }

        /// <summary>El momento: texto, persona, lugar y sus dos opciones (la 1.ª va a la izquierda).</summary>
        public EventView Moment { get; }

        /// <summary>Cuándo llegó: "Abril · 24 años".</summary>
        public string When { get; }

        /// <summary>Lo que toca, como ids de <see cref="Events.CardTouches.Ids"/> (para el ícono de cada punto).</summary>
        public IReadOnlyList<string> TouchIds { get; }

        /// <summary>Lo que toca, en palabras ("Dinero", "Tu gente"), en el mismo orden.</summary>
        public IReadOnlyList<string> Touches { get; }

        /// <summary>Dónde pasa, con esa persona, si el lugar tiene escena; null si no.</summary>
        public MomentSceneView? Scene { get; }
    }
}
