namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien en la pantalla de roomies (D7a-3): quien vive contigo, alguien que conoces o quien respondió tu aviso.</summary>
    public sealed class RoommateRowView
    {
        public RoommateRowView(int personId, string name, string line, string answer, bool wouldSayYes)
        {
            PersonId = personId;
            Name = name;
            Line = line;
            Answer = answer;
            WouldSayYes = wouldSayYes;
        }

        /// <summary>Su id.</summary>
        public int PersonId { get; }

        /// <summary>"Camila, tu amiga".</summary>
        public string Name { get; }

        /// <summary>"Trabaja · gana $700.000".</summary>
        public string Line { get; }

        /// <summary>Lo que te diría: "¡Sí! Justo estaba buscando" o "No sé si me alcanza".</summary>
        public string Answer { get; }

        /// <summary>Si diría que sí.</summary>
        public bool WouldSayYes { get; }
    }
}
