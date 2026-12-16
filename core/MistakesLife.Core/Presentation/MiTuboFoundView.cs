namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que se descubre en tu canal de MiTubo (cortos, series, colaborar, combinaciones).</summary>
    public sealed class MiTuboFoundView
    {
        public MiTuboFoundView(string id, string name, string how, string what, bool done)
        {
            Id = id;
            Name = name;
            How = how;
            What = what;
            Done = done;
        }

        /// <summary>Su id (MiTuboStudioRules.Found…).</summary>
        public string Id { get; }

        /// <summary>Cómo se llama.</summary>
        public string Name { get; }

        /// <summary>Cómo se descubre.</summary>
        public string How { get; }

        /// <summary>Qué te abre.</summary>
        public string What { get; }

        /// <summary>Si ya lo descubriste.</summary>
        public bool Done { get; }
    }
}
