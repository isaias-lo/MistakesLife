using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un tipo de vivienda que se puede arrendar en el país. Hay dos clases: las <b>genéricas</b>
    /// ("vivienda.pieza", "vivienda.departamento", "vivienda.casa"), que los eventos arriendan con
    /// jugador.arrendar() y tienen precio en toda comuna; y las <b>viviendas con aviso</b> (D7a,
    /// aprobadas por Isaias el 28-11-2026: 3 por clase), que tienen clase, metros y dormitorios, se
    /// publican en los avisos de las comunas donde tienen precio ("arriendos") y se arriendan
    /// cumpliendo lo que piden (ver Economy.ListingRules).
    /// </summary>
    public sealed class HousingTypeDefinition
    {
        /// <summary>Id que empieza con "vivienda.".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Si el arriendo ya incluye la luz, el agua y el internet (como pasa casi
        /// siempre en una pieza). Los eventos lo leen con jugador.cuentas_incluidas.
        /// </summary>
        [JsonProperty("incluye_cuentas")]
        public bool IncludesBills { get; set; }

        /// <summary>
        /// La forma de la vivienda: el id genérico al que se parece ("vivienda.departamento" para un
        /// depto de 2 dormitorios). La usan la escena (cómo se dibuja la casa) y los eventos
        /// (jugador.vivienda_forma). Vacío en las genéricas: su forma son ellas mismas.
        /// </summary>
        [JsonProperty("forma")]
        public string? Form { get; set; }

        /// <summary>La forma de la vivienda, o su propio id si es genérica.</summary>
        public string FormId => string.IsNullOrEmpty(Form) ? Id : Form!;

        /// <summary>
        /// Clase de la vivienda ("baja", "media" o "alta"), o null en las genéricas. Solo las que
        /// tienen clase se publican en los avisos.
        /// </summary>
        [JsonProperty("clase")]
        public string? Class { get; set; }

        /// <summary>Si se publica en los avisos (tiene clase).</summary>
        public bool Listed => !string.IsNullOrEmpty(Class);

        /// <summary>Metros cuadrados útiles.</summary>
        [JsonProperty("m2")]
        public int Area { get; set; }

        [JsonProperty("dormitorios")]
        public int Bedrooms { get; set; }

        /// <summary>Baños propios (0 en una pieza con baño compartido).</summary>
        [JsonProperty("banos")]
        public int Bathrooms { get; set; }

        /// <summary>Pisos del edificio, en los departamentos (el aviso cae en uno de ellos); 0 en casas y piezas.</summary>
        [JsonProperty("pisos_edificio")]
        public int BuildingFloors { get; set; }

        /// <summary>Lo que dice el aviso además de los metros (claves de texto: "detalle.sin_ascensor").</summary>
        [JsonProperty("detalles")]
        public List<string> Details { get; set; } = new List<string>();
    }
}
