namespace MistakesLife.Core.Presentation
{
    /// <summary>Alguien que llegó o que ya no sale en la foto familiar de un año (idea 3).</summary>
    public sealed class FamilyChangeView
    {
        public FamilyChangeView(int personId, string name, string why, bool arrived)
        {
            PersonId = personId;
            Name = name;
            Why = why;
            Arrived = arrived;
        }

        public int PersonId { get; }

        public string Name { get; }

        /// <summary>Por qué ya no sale ("murió", "vive en otra casa"); vacío si llegó.</summary>
        public string Why { get; }

        /// <summary>Si llegó (si no, ya no sale).</summary>
        public bool Arrived { get; }
    }
}
