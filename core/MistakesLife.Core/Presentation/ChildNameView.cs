using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La hoja del Registro Civil para ponerle nombre a la guagua (D8-5c-2, boceto K e idea 85).</summary>
    public sealed class ChildNameView
    {
        public int ChildId { get; set; }

        /// <summary>"Tu hija" o "Tu hijo".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>"Nace en marzo".</summary>
        public string Born { get; set; } = string.Empty;

        /// <summary>Los apellidos, en el orden que eligieron: "Fuentes Rojas".</summary>
        public string Surnames { get; set; } = string.Empty;

        /// <summary>Con quién lo eligen, o null si elige solo.</summary>
        public int? PartnerId { get; set; }

        public string PartnerName { get; set; } = string.Empty;

        /// <summary>El nombre que propone su pareja, o vacío.</summary>
        public string PartnerProposal { get; set; } = string.Empty;

        /// <summary>Lo que dice al proponerlo: "“A mí me gusta Emilia.”".</summary>
        public string PartnerQuote { get; set; } = string.Empty;

        /// <summary>Los nombres para elegir, en el orden en que los muestra el dado.</summary>
        public IReadOnlyList<string> Suggestions { get; set; } = new List<string>();
    }
}
