namespace MistakesLife.Core.Presentation
{
    /// <summary>"En la vida de Vicente" (idea 12): qué podría hacer hoy con una compra en la vida que se está jugando.</summary>
    public sealed class StoreFitView
    {
        public StoreFitView(string title, string line, bool today)
        {
            Title = title;
            Line = line;
            Today = today;
        }

        /// <summary>"En la vida de Vicente, 22 años".</summary>
        public string Title { get; }

        /// <summary>Lo que podría hacer hoy, o lo que le falta.</summary>
        public string Line { get; }

        /// <summary>Si podría usarla hoy mismo.</summary>
        public bool Today { get; }
    }
}
