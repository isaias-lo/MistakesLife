namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien de tu gente a quien le puedes pedir plata para el dividendo (idea 7), con su cara.</summary>
    public sealed class HomeLenderView
    {
        public HomeLenderView(int personId, string name, string line, string button)
        {
            PersonId = personId;
            Name = name;
            Line = line;
            Button = button;
        }

        public int PersonId { get; }

        public string Name { get; }

        /// <summary>Qué es tuyo y en qué anda ("Mamá · trabaja").</summary>
        public string Line { get; }

        /// <summary>"Pedirle $1.789.700".</summary>
        public string Button { get; }
    }
}
