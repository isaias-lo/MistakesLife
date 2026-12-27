using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Los tratamientos de fertilidad de un país (D8-5b): sus caminos y cuánto resulta cada intento según la edad
    /// de quien se embaraza. Va en <c>"tratamiento_fertilidad"</c> de un archivo <c>salud/</c> del paquete del país.
    /// </summary>
    public sealed class FertilityCareDefinition
    {
        /// <summary>Los caminos, en el orden en que se muestran.</summary>
        [JsonProperty("caminos", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FertilityPathDefinition> Paths { get; set; } = new List<FertilityPathDefinition>();

        /// <summary>Probabilidad de que un intento de inseminación termine en embarazo, por edad.</summary>
        [JsonProperty("exito_inseminacion", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FertilityAgeRate> InseminationSuccess { get; set; } = new List<FertilityAgeRate>();

        /// <summary>Probabilidad de que un intento de in vitro termine en embarazo, por edad.</summary>
        [JsonProperty("exito_in_vitro", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FertilityAgeRate> InVitroSuccess { get; set; } = new List<FertilityAgeRate>();

        /// <summary>Dónde se hacen los exámenes (un lugar de salud del país): ahí conocen a la médica que les da los resultados.</summary>
        [JsonProperty("lugar_examenes")]
        public string? ExamPlace { get; set; }

        /// <summary>Lo que cuesta congelar óvulos en una clínica (D8-5b-2, boceto F), en dinero de los paquetes; 0 = no se puede.</summary>
        [JsonProperty("precio_congelar_ovulos")]
        public decimal FreezeEggsPrice { get; set; }

        /// <summary>La opción de servicio (cuota mensual) que mantiene los óvulos congelados; si se cancela, se pierden.</summary>
        [JsonProperty("mantencion_congelados")]
        public string? FrozenUpkeep { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        [JsonIgnore]
        public string? CountryId { get; set; }
    }
}
