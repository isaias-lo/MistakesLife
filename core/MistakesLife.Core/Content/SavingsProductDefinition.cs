using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un producto de "economia.bancos.ahorro.productos" (D6-3c). Lo que gana se cuenta sobre la
    /// inflación del país en ese momento, como en la vida real (una cuenta de ahorro en UF sigue a
    /// la inflación y suma un poco; un depósito a plazo paga una tasa que va con las tasas del país).
    /// </summary>
    public sealed class SavingsProductDefinition
    {
        /// <summary>La cuenta de ahorro: sacas cuando quieras.</summary>
        public const string Account = "cuenta";

        /// <summary>El depósito a plazo: no se saca hasta que vence; la tasa queda fija al abrirlo.</summary>
        public const string Deposit = "deposito";

        /// <summary>El fondo de renta fija: sale en 1 o 2 días; un mes malo puede bajar.</summary>
        public const string Fund = "fondo";

        /// <summary>Id del producto (ahorro.chile.deposito). Su nombre va en la tabla de idioma.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>"cuenta", "deposito" o "fondo".</summary>
        [JsonProperty("tipo", Required = Required.Always)]
        public string Kind { get; set; } = string.Empty;

        /// <summary>Lo que gana al año por sobre la inflación (0.01 = 1 %), ya descontada la comisión.</summary>
        [JsonProperty("tasa_real")]
        public double RealRate { get; set; }

        /// <summary>
        /// Solo para lo que paga una tasa fija en pesos sin seguir a la inflación: lo que gana al año
        /// pase lo que pase con los precios (la caja de ahorro argentina no paga nada: 0). Si está,
        /// manda sobre "tasa_real".
        /// </summary>
        [JsonProperty("tasa_nominal")]
        public double? NominalRate { get; set; }

        /// <summary>Solo el depósito: los plazos que se pueden elegir, en días (30, 90, 365).</summary>
        [JsonProperty("plazos_dias")]
        public List<int> TermsDays { get; set; } = new List<int>();

        /// <summary>Solo el fondo: cuánto se puede mover lo que gana en un mes, para arriba o para abajo (tasa anual).</summary>
        [JsonProperty("variacion_anual")]
        public double AnnualSwing { get; set; }

        /// <summary>Solo el fondo: qué parte del golpe de una recesión o crisis ("golpe_fondos") le llega (0.1 = una décima).</summary>
        [JsonProperty("parte_golpe")]
        public double ShockShare { get; set; }
    }
}
