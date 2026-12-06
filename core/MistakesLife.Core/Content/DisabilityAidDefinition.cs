using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una ayuda técnica para vivir con una secuela (D8-3b parte 3, bocetos aprobados por Isaias el
    /// 05-12-2026): silla de ruedas, bastón, barra de apoyo, lupa con luz. Se compra nueva o usada a
    /// precio de tienda, o se postula a la ayuda del Estado. Tenerla cambia algo de la vida: vuelven
    /// los momentos fuera de la casa, se rinde como antes en la pega o se cae menos en la casa.
    /// </summary>
    public sealed class DisabilityAidDefinition
    {
        /// <summary>Id y clave de texto ("ayuda.silla_ruedas"); "<id>.detalle" dice para qué sirve.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Las secuelas para las que sirve.</summary>
        [JsonProperty("secuelas", Required = Required.Always)]
        public List<string> SequelIds { get; set; } = new List<string>();

        /// <summary>"total" o "parcial" si solo sirve con ese grado de invalidez; vacío, con cualquiera.</summary>
        [JsonProperty("grado")]
        public string Degree { get; set; } = string.Empty;

        /// <summary>Precio nueva en tienda, en dinero de los paquetes.</summary>
        [JsonProperty("precio", Required = Required.Always)]
        public decimal Price { get; set; }

        /// <summary>Precio usada por un aviso de segunda mano, o 0 si no se vende usada.</summary>
        [JsonProperty("precio_usada")]
        public decimal UsedPrice { get; set; }

        /// <summary>Si la ayuda del Estado la financia (en Chile, las ayudas técnicas de Senadis).</summary>
        [JsonProperty("ayuda_estado")]
        public bool StateFunded { get; set; }

        /// <summary>La ficha de "lo que no puedes" que vuelves a poder con ella, o vacío.</summary>
        [JsonProperty("devuelve")]
        public string Restores { get; set; } = string.Empty;

        /// <summary>Lugares de los momentos que no pasan mientras no la tienes (casi no sales de la casa).</summary>
        [JsonProperty("sin_ella_no_pasan")]
        public List<string> HeldPlaces { get; set; } = new List<string>();

        /// <summary>Cuánto baja el desempeño en la pega cada mes mientras no la tienes.</summary>
        [JsonProperty("sin_ella_rindes_menos")]
        public int WorkPenalty { get; set; }

        /// <summary>Cuánto baja el riesgo de caerte en la casa con ella (de 0 a 1).</summary>
        [JsonProperty("baja_caidas")]
        public double FallReduction { get; set; }
    }
}
