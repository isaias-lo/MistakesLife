using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Una comuna o barrio dentro de una ciudad.</summary>
    public sealed class CommuneDefinition
    {
        /// <summary>Por ejemplo "comuna.puente_alto".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Qué tan probable es nacer aquí (por ejemplo, su población).</summary>
        [JsonProperty("peso_nacimiento")]
        public int BirthWeight { get; set; } = 1;

        /// <summary>Nivel socioeconómico mínimo de un hogar de esta comuna (0 a 100).</summary>
        [JsonProperty("nivel_hogar_min")]
        public int HouseholdLevelMin { get; set; }

        /// <summary>Nivel socioeconómico máximo de un hogar de esta comuna (0 a 100).</summary>
        [JsonProperty("nivel_hogar_max")]
        public int HouseholdLevelMax { get; set; } = 100;

        /// <summary>
        /// Arriendo mensual típico de cada tipo de vivienda en la comuna (por id de
        /// "economia.vivienda.tipos"), en dinero de los paquetes. Es el precio de
        /// un contrato nuevo; lo lee la función arriendo('vivienda.pieza').
        /// </summary>
        [JsonProperty("arriendos")]
        public Dictionary<string, decimal> Rents { get; set; } = new Dictionary<string, decimal>();

        /// <summary>
        /// Precio de venta típico de cada vivienda con aviso en la comuna (D7b), en la unidad de
        /// "economia.vivienda.comprar" (UF en Chile). Sale de lo que se pagó por metro cuadrado en la
        /// comuna; fuentes en SOURCES.md del país.
        /// </summary>
        [JsonProperty("ventas")]
        public Dictionary<string, decimal> SalePrices { get; set; } = new Dictionary<string, decimal>();

        /// <summary>
        /// Gastos comunes al mes de las viviendas que los pagan (deptos y condominios), por tipo de
        /// vivienda, en dinero de los paquetes.
        /// </summary>
        [JsonProperty("gastos_comunes")]
        public Dictionary<string, decimal> CommonFees { get; set; } = new Dictionary<string, decimal>();

        /// <summary>
        /// Comisión de la inmobiliaria o corredora en esta comuna, como parte de un mes de arriendo,
        /// cuando la ley local la cambia (D7a-6: en la Ciudad de Buenos Aires el inquilino no la paga,
        /// Ley 5859). Null: la del país ("economia.vivienda.arrendar.comision_corredora").
        /// </summary>
        [JsonProperty("comision_corredora")]
        public double? AgencyFee { get; set; }

        /// <summary>Clase de la comuna en el mapa ("baja", "media" o "alta"), o null si no está en el mapa de Dónde vives.</summary>
        [JsonProperty("clase")]
        public string? Class { get; set; }

        /// <summary>Minutos de viaje de ida a la pega o al estudio, en transporte público (D7a).</summary>
        [JsonProperty("traslado_minutos")]
        public int CommuteMinutes { get; set; }

        /// <summary>
        /// Tardes libres al mes que se van en el viaje a la pega o al estudio (acuerdo con Isaias del
        /// 28-11-2026: el traslado gasta tardes). Solo cuentan para quien trabaja o estudia una carrera.
        /// </summary>
        [JsonProperty("tardes_traslado")]
        public int CommuteAfternoons { get; set; }

        /// <summary>Cómo se llega a la pega desde aquí (clave de texto: "traslado.metro_l4").</summary>
        [JsonProperty("traslado_como")]
        public string? CommuteHow { get; set; }

        /// <summary>Datos reales para la ficha de la comuna (D7a-5b): delitos, colegios, consultorios. Null si no hay.</summary>
        [JsonProperty("ficha")]
        public CommuneFactsDefinition? Facts { get; set; }

        /// <summary>Cómo se ve su calle en la escena del barrio (D7a-5d), o null: se dibuja la calle de siempre.</summary>
        [JsonProperty("calle")]
        public CommuneStreetDefinition? Street { get; set; }

        /// <summary>
        /// Las viviendas de las familias de la comuna según el nivel del hogar, de menor a mayor
        /// (D7a-5f). Vacía si el paquete no las describe: la casa de la familia se ve como antes.
        /// </summary>
        [JsonProperty("casa_familia")]
        public List<CommuneFamilyHomeDefinition> FamilyHomes { get; set; } = new List<CommuneFamilyHomeDefinition>();

        /// <summary>
        /// La vivienda de una familia de esta comuna con ese nivel del hogar: la primera cuyo
        /// "hasta_nivel" alcanza, o la última si el nivel es más alto. Null si la comuna no las describe.
        /// </summary>
        public string? FamilyHomeFor(int householdLevel)
        {
            foreach (CommuneFamilyHomeDefinition home in FamilyHomes)
            {
                if (householdLevel <= home.UpToLevel)
                {
                    return home.Dwelling;
                }
            }

            return FamilyHomes.Count == 0 ? null : FamilyHomes[FamilyHomes.Count - 1].Dwelling;
        }

        /// <summary>Los gastos comunes de ese tipo de vivienda aquí (0 si no tiene).</summary>
        public decimal CommonFeeOf(string typeId) => CommonFees.TryGetValue(typeId, out decimal fee) ? fee : 0;

        /// <summary>El precio de venta típico de esa vivienda aquí, en la unidad del país, o null si no se vende aquí.</summary>
        public decimal? SalePriceOf(string typeId) => SalePrices.TryGetValue(typeId, out decimal price) ? price : (decimal?)null;

        /// <summary>El arriendo típico de ese tipo de vivienda aquí, o null si la comuna no lo tiene.</summary>
        public decimal? RentOf(string typeId) => Rents.TryGetValue(typeId, out decimal rent) ? rent : (decimal?)null;
    }
}
