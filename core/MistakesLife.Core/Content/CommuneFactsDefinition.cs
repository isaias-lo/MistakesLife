using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Los datos reales de una comuna para su ficha en Dónde vives (D7a-5b): delitos, colegios y
    /// consultorios, con el año de cada uno. Cada dato es opcional: lo que no se sabe no se muestra
    /// (nada inventado). Las fuentes van en SOURCES.md del país.
    /// </summary>
    public sealed class CommuneFactsDefinition
    {
        /// <summary>Denuncias de delitos de mayor connotación social por cada 100 mil habitantes.</summary>
        [JsonProperty("denuncias_100mil")]
        public double? CrimeReportsPer100k { get; set; }

        /// <summary>El año de esas denuncias.</summary>
        [JsonProperty("denuncias_ano")]
        public int? CrimeReportsYear { get; set; }

        /// <summary>Colegios municipales (o de los servicios locales de educación).</summary>
        [JsonProperty("colegios_publicos")]
        public int? PublicSchools { get; set; }

        /// <summary>Colegios particulares subvencionados.</summary>
        [JsonProperty("colegios_subvencionados")]
        public int? SubsidizedSchools { get; set; }

        /// <summary>Colegios particulares pagados.</summary>
        [JsonProperty("colegios_pagados")]
        public int? PrivateSchools { get; set; }

        /// <summary>El año de la cuenta de colegios.</summary>
        [JsonProperty("colegios_ano")]
        public int? SchoolsYear { get; set; }

        /// <summary>Consultorios públicos de atención primaria (en Chile, los CESFAM).</summary>
        [JsonProperty("consultorios")]
        public int? Clinics { get; set; }

        /// <summary>El año de la cuenta de consultorios.</summary>
        [JsonProperty("consultorios_ano")]
        public int? ClinicsYear { get; set; }
    }
}
