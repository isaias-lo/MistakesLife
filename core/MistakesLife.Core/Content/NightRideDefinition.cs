using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una forma de volver a la casa de noche (<c>vuelta.cabify</c>, <c>vuelta.micro_nocturna</c>,
    /// <c>vuelta.caminar</c>): su precio y el riesgo de cada cosa que puede pasar en una noche.
    /// Su id es la clave de su nombre en lang/.
    /// </summary>
    public sealed class NightRideDefinition
    {
        /// <summary>Id estable: <c>vuelta.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Lo que cuesta, en dinero de los paquetes (0 si es gratis).</summary>
        [JsonProperty("precio")]
        public decimal Price { get; set; }

        /// <summary>
        /// Marca que necesita para poder elegirse (<c>tiene_auto</c>: solo quien tiene auto propio
        /// puede volver manejando). La pone el módulo que da lo necesario.
        /// </summary>
        [JsonProperty("marca")]
        public string? RequiredFlag { get; set; }

        /// <summary>
        /// Probabilidad de cada cosa que puede pasar en una noche volviendo así (<c>hurto</c>,
        /// <c>asalto</c>, <c>caida</c>, <c>choque</c>), de 0 a 1.
        /// </summary>
        [JsonProperty("riesgos")]
        public Dictionary<string, double> Risks { get; set; } = new Dictionary<string, double>(StringComparer.Ordinal);

        /// <summary>El dibujo de la caja en la pantalla de la vuelta (un emoji: 📱; sin ícono si no hay imagen, como el auto).</summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        /// <summary>
        /// Lo que baja el riesgo o ayuda al volver así (claves de lang/), con timbre ✓ en la caja
        /// (D8-E2c: "Puerta a puerta").
        /// </summary>
        [JsonProperty("a_favor")]
        public List<string> Pros { get; set; } = new List<string>();

        /// <summary>Lo que sube el riesgo o cuesta al volver así (claves de lang/), con timbre ▲.</summary>
        [JsonProperty("en_contra")]
        public List<string> Cons { get; set; } = new List<string>();
    }
}
