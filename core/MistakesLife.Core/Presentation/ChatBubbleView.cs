namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mensaje de una conversación de Mensajito, ya con su texto.</summary>
    public sealed class ChatBubbleView
    {
        public ChatBubbleView(string text, bool fromPlayer, string day)
        {
            Text = text;
            FromPlayer = fromPlayer;
            Day = day;
        }

        public string Text { get; }

        /// <summary>Si lo mandó el jugador (va a la derecha, en verde).</summary>
        public bool FromPlayer { get; }

        /// <summary>Cuándo fue, como separador del día: "Esta semana", "Hace 2 meses".</summary>
        public string Day { get; }

        /// <summary>
        /// El comprobante que viene como foto con este mensaje (idea 56), o null. Lo dice el
        /// <c>"comprobante"</c> del mensaje en el paquete.
        /// </summary>
        public ChatReceiptView? Receipt { get; internal set; }

        /// <summary>
        /// Con los tuyos, si ya lo leyó (✓✓ azul) o solo le llegó (✓✓ gris): lo lee la semana
        /// siguiente, o antes si te contestó (idea 11 del 27-12-2026).
        /// </summary>
        public bool Seen { get; internal set; }

        /// <summary>Si es una nota de voz: lo que dice va en <see cref="Text"/> (nada depende solo del sonido).</summary>
        public bool IsVoice { get; internal set; }

        /// <summary>Cuánto dura la nota de voz ("0:14"); vacío si no es nota de voz.</summary>
        public string VoiceLength { get; internal set; } = string.Empty;

        /// <summary>La foto que mandó, desde donde está (la escena 3D de ese lugar con esa persona), o null.</summary>
        public OutingView? Photo { get; internal set; }
    }
}
