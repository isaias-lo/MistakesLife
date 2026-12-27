namespace MistakesLife.Core.Presentation
{
    /// <summary>La portada del menú cuando ya tienes una vida: quién eres y qué viene.</summary>
    public sealed class CoverView
    {
        public CoverView(string who, string headline, HomeMemberView you)
        {
            Who = who;
            Headline = headline;
            You = you;
        }

        /// <summary>"17 años, Puente Alto".</summary>
        public string Who { get; }

        /// <summary>"Máximo, la PAES es en noviembre": lo próximo de verdad en tu vida.</summary>
        public string Headline { get; }

        public HomeMemberView You { get; }
    }
}
