using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El aviso abierto (D7a-3): la vivienda, lo que cuesta entrar, lo que te piden y las salidas.</summary>
    public sealed class ListingDetailView
    {
        public ListingDetailView(string id, string typeId, string formId, string title, string details, string rentLabel, string feesLabel, string entryLabel, string entryNote, string byLabel, IReadOnlyList<RequirementView> requirements, bool canRent, IReadOnlyList<HousingOutView> outs, string classId, bool visited, int afternoonsLeft)
        {
            Visited = visited;
            AfternoonsLeft = afternoonsLeft;
            Class = classId;
            Id = id;
            TypeId = typeId;
            FormId = formId;
            Title = title;
            Details = details;
            RentLabel = rentLabel;
            FeesLabel = feesLabel;
            EntryLabel = entryLabel;
            EntryNote = entryNote;
            ByLabel = byLabel;
            Requirements = requirements;
            CanRent = canRent;
            Outs = outs;
        }

        /// <summary>Si ya fuiste a verla este mes: postular de nuevo (con aval, con roomies) no gasta otra tarde.</summary>
        public bool Visited { get; }

        /// <summary>Las tardes libres que te quedan este mes: ir a verla gasta una.</summary>
        public int AfternoonsLeft { get; }

        /// <summary>El id del aviso.</summary>
        public string Id { get; }

        /// <summary>"vivienda.depto_dos_dormitorios".</summary>
        public string TypeId { get; }

        /// <summary>"vivienda.departamento".</summary>
        public string FormId { get; }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>"55 m² · 2 dormitorios · 1 baño · 4º piso · Edificio con ascensor".</summary>
        public string Details { get; }

        /// <summary>"$450.000".</summary>
        public string RentLabel { get; }

        /// <summary>"$60.000" o vacío si no tiene gastos comunes.</summary>
        public string FeesLabel { get; }

        /// <summary>"$1.167.750".</summary>
        public string EntryLabel { get; }

        /// <summary>"garantía + mes adelantado + comisión (50 % + IVA)".</summary>
        public string EntryNote { get; }

        /// <summary>"Lo publica una corredora" o "Directo del dueño".</summary>
        public string ByLabel { get; }

        /// <summary>Lo que te piden, cada cosa con si la cumples.</summary>
        public IReadOnlyList<RequirementView> Requirements { get; }

        /// <summary>Si hoy te lo arriendan solo.</summary>
        public bool CanRent { get; }

        /// <summary>Lo que puedes hacer si no (vacío si sí).</summary>
        public IReadOnlyList<HousingOutView> Outs { get; }

        /// <summary>La clase de la vivienda, "baja", "media" o "alta" (para la foto 3D mientras no hay modelo propio).</summary>
        public string Class { get; }
    }
}
