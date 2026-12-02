namespace MistakesLife.Core.Presentation
{
    /// <summary>Un lugar al que se puede invitar a una primera cita.</summary>
    public sealed class FlechazoPlaceView
    {
        public FlechazoPlaceView(int index, string name, string note)
        {
            Index = index;
            Name = name;
            Note = note;
        }

        public int Index { get; }

        /// <summary>"Un café".</summary>
        public string Name { get; }

        /// <summary>Qué cuesta y cuándo: "Cerca de su casa · pagas tú o a medias".</summary>
        public string Note { get; }
    }
}
