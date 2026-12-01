namespace MistakesLife.Core.Presentation
{
    /// <summary>Un globo de la conversación escrita de una llamada: quién habla y qué dice.</summary>
    public sealed class CallLineView
    {
        public CallLineView(string speaker, string text, bool mine)
        {
            Speaker = speaker;
            Text = text;
            Mine = mine;
        }

        /// <summary>El nombre arriba del globo (en mayúsculas), para que no dependa solo del color.</summary>
        public string Speaker { get; }

        public string Text { get; }

        /// <summary>Si lo dice el jugador.</summary>
        public bool Mine { get; }
    }
}
