namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso en la lista de una comuna (D7a-3), como en un portal.</summary>
    public sealed class ListingRowView
    {
        public ListingRowView(string id, string typeId, string formId, string title, string details, string extra, string rentLabel, bool affordable, string whyNot, string classId)
        {
            Class = classId;
            Id = id;
            TypeId = typeId;
            FormId = formId;
            Title = title;
            Details = details;
            Extra = extra;
            RentLabel = rentLabel;
            Affordable = affordable;
            WhyNot = whyNot;
        }

        /// <summary>El id del aviso (para abrirlo).</summary>
        public string Id { get; }

        /// <summary>"vivienda.depto_dos_dormitorios" (para la foto 3D).</summary>
        public string TypeId { get; }

        /// <summary>La forma genérica, "vivienda.departamento" (para la foto 3D si no hay modelo propio).</summary>
        public string FormId { get; }

        /// <summary>"Depto de 2 dormitorios".</summary>
        public string Title { get; }

        /// <summary>"55 m² · 2 dormitorios · 1 baño · 4º piso".</summary>
        public string Details { get; }

        /// <summary>"+ $60.000 gastos comunes · corredora".</summary>
        public string Extra { get; }

        /// <summary>"$450.000".</summary>
        public string RentLabel { get; }

        /// <summary>Si hoy te lo arriendan solo (si no, se ve apagado).</summary>
        public bool Affordable { get; }

        /// <summary>Por qué no, en corto: "piden ganar $1.350.000". Vacío si te alcanza.</summary>
        public string WhyNot { get; }

        /// <summary>La clase de la vivienda, "baja", "media" o "alta" (para la foto 3D mientras no hay modelo propio).</summary>
        public string Class { get; }
    }
}
