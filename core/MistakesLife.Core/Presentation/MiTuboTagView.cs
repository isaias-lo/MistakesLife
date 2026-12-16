namespace MistakesLife.Core.Presentation
{
    /// <summary>Un timbre de la carta de idea: SE BUSCA, MUCHA COMPETENCIA, ★ COMBINACIÓN, SALE ELLA, RIESGO.</summary>
    public sealed class MiTuboTagView
    {
        public MiTuboTagView(string text, string kind)
        {
            Text = text;
            Kind = kind;
        }

        /// <summary>Lo que dice.</summary>
        public string Text { get; }

        /// <summary>bueno, malo, estrella o aviso (con su ícono: el color nunca solo).</summary>
        public string Kind { get; }
    }
}
