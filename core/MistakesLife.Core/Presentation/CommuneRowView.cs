namespace MistakesLife.Core.Presentation
{
    /// <summary>Una comuna en el mapa de la ciudad (D7a-3).</summary>
    public sealed class CommuneRowView
    {
        public CommuneRowView(string id, string name, string classLabel, string @class, string fromLabel, bool isHere)
        {
            Id = id;
            Name = name;
            ClassLabel = classLabel;
            Class = @class;
            FromLabel = fromLabel;
            IsHere = isHere;
        }

        /// <summary>"comuna.maipu".</summary>
        public string Id { get; }

        /// <summary>"Maipú".</summary>
        public string Name { get; }

        /// <summary>"clase media".</summary>
        public string ClassLabel { get; }

        /// <summary>La clase del paquete: "baja", "media" o "alta" (para el color de la etiqueta).</summary>
        public string Class { get; }

        /// <summary>"desde $450.000".</summary>
        public string FromLabel { get; }

        /// <summary>Si vives en esa comuna.</summary>
        public bool IsHere { get; }
    }
}
