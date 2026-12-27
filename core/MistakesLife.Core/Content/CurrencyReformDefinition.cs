using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un país que le quita ceros a su moneda cuando los precios crecen demasiado (campo "quitar_ceros" de
    /// "economia.inflacion"), como hizo Argentina en 1970, 1983, 1985 y 1992. Nadie gana ni pierde: precios,
    /// sueldos, ahorros y deudas se escriben con menos ceros. Si el campo falta, la moneda nunca cambia.
    /// </summary>
    public sealed class CurrencyReformDefinition
    {
        /// <summary>Cuántos ceros se quitan cada vez (3 = 1.000 pesos viejos pasan a ser 1 peso nuevo).</summary>
        [JsonProperty("ceros", Required = Required.Always)]
        public int Zeros { get; set; }

        /// <summary>Cuántas veces los precios de hoy tienen que costar las cosas, en la moneda del momento, para que se quiten.</summary>
        [JsonProperty("al_llegar", Required = Required.Always)]
        public double Threshold { get; set; }

        /// <summary>La línea del diario del jugador que vive ahí ("diario.").</summary>
        [JsonProperty("diario", Required = Required.Always)]
        public string Journal { get; set; } = string.Empty;
    }
}
