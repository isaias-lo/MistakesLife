using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "sellos" de country.json (D15-6f, idea 30 aprobada por Isaias el 06-12-2026): cuántas
    /// vidas de ese país logran cada sello del expediente cerrado, medido jugando muchas vidas con el
    /// simulador del juego (tools/MistakesLife.Simulator, sección "Sellos"). No es un dato de la
    /// vida real: es lo que pasa en el juego, y así se dice al jugador.
    /// </summary>
    public sealed class SealOddsDefinition
    {
        /// <summary>Desde qué parte se dice "N de cada 10" (más raro: "1 de cada N").</summary>
        public const double TenthsFrom = 0.095;

        /// <summary>Desde qué parte se dice "casi todas las vidas".</summary>
        public const double AlmostAll = 0.95;

        /// <summary>Cuántas vidas jugó el simulador para medirlo.</summary>
        [JsonProperty("vidas", Required = Required.Always)]
        public int Lives { get; set; }

        /// <summary>Qué parte de las vidas logra cada sello, de 0 a 1 ("pareja": 0.81).</summary>
        [JsonProperty("logran", Required = Required.Always)]
        public Dictionary<string, double> Shares { get; set; } = new Dictionary<string, double>();
    }
}
