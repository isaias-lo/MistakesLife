namespace MistakesLife.Core.Presentation
{
    /// <summary>Una opción del estudio de MiTubo (un nombre de canal, un largo, una miniatura, un título).</summary>
    public sealed class MiTuboChoiceView
    {
        public MiTuboChoiceView(string id, string name, string note, bool open)
        {
            Id = id;
            Name = name;
            Note = note;
            Open = open;
        }

        /// <summary>Su id (o su número, en texto).</summary>
        public string Id { get; }

        /// <summary>Lo que dice.</summary>
        public string Name { get; }

        /// <summary>Lo que cambia, en una línea.</summary>
        public string Note { get; }

        /// <summary>Si se puede elegir (si no, Note dice cómo se abre).</summary>
        public bool Open { get; }
    }
}
