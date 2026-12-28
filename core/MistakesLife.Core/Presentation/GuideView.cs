namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Alguien de tu gente te muestra una parte del juego la primera vez que la necesitas (B3, aprobado por Isaias el
    /// 27-12-2026): quién habla, qué te dice y qué botón de la barra se destaca.
    /// </summary>
    public sealed class GuideView
    {
        public GuideView(string barId, int personId, string name, string text, string news)
        {
            BarId = barId;
            PersonId = personId;
            Name = name;
            Text = text;
            News = news;
        }

        /// <summary>El botón que se destaca: <see cref="BarButtonView.FreeTime"/> o <see cref="BarButtonView.City"/>. También es el id para recordar que ya se vio.</summary>
        public string BarId { get; }

        public int PersonId { get; }

        /// <summary>"Sofía" o "Tu mamá".</summary>
        public string Name { get; }

        /// <summary>Lo que te dice, en el globo.</summary>
        public string Text { get; }

        /// <summary>La noticia que queda debajo: "Sofía te está esperando para ir a la plaza."</summary>
        public string News { get; }

        /// <summary>El plan que te propone, para que sea lo primero que veas en Tiempo libre; null en Ciudad.</summary>
        public LeisurePlanView? Plan { get; set; }
    }
}
