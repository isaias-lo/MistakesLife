using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// La noche de un país (enfermedades conectadas, parte 2, aprobada por Isaias el 06-12-2026):
    /// las formas de volver a la casa después de salir, con su precio y el riesgo real de cada una
    /// (campo <c>noche</c> de country.json). Lo que pasa de vuelta (un hurto, un asalto, una caída,
    /// un choque) lo resuelve <see cref="Night.NightRules"/>; cómo se vive, los eventos con
    /// <c>"fecha": "noche"</c>.
    /// </summary>
    public sealed class NightDefinition
    {
        /// <summary>Las formas de volver, en el orden en que se ofrecen.</summary>
        [JsonProperty("vueltas")]
        public List<NightRideDefinition> Rides { get; set; } = new List<NightRideDefinition>();

        /// <summary>
        /// Cómo vuelve quien todavía no eligió (su costumbre): con ella se juegan las noches de su
        /// horario que no son momento.
        /// </summary>
        [JsonProperty("costumbre", Required = Required.Always)]
        public string DefaultRide { get; set; } = string.Empty;

        /// <summary>
        /// La actividad del horario que es salir de noche: cada bloque es una noche afuera que se
        /// vuelve con la costumbre del jugador.
        /// </summary>
        [JsonProperty("actividad", Required = Required.Always)]
        public string Activity { get; set; } = string.Empty;

        /// <summary>
        /// Por cuánto se multiplican los riesgos cuando se queda hasta que cierran (más tarde, más
        /// alcohol). Estimación marcada en SOURCES.md.
        /// </summary>
        [JsonProperty("hasta_tarde")]
        public double LateFactor { get; set; } = 1;

        /// <summary>Lo que pasa si te roban el celular y entran a tus apps (D8-E2b), o null si el país no lo tiene.</summary>
        [JsonProperty("fraude")]
        public FraudDefinition? Fraud { get; set; }

        /// <summary>
        /// La foto de la noche (D8-E2d-2, idea 38): la de instante/ que se ofrece al llegar bien a la
        /// casa después de quedarse hasta que cierran, o null si el país no la tiene.
        /// </summary>
        [JsonProperty("foto")]
        public string? Photo { get; set; }

        public NightRideDefinition? Ride(string? id) => id == null ? null : Rides.FirstOrDefault(r => r.Id == id);
    }
}
