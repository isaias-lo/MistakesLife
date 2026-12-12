using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// El tiempo libre del país (acordado con Isaias el 12-12-2026): cuántos ratos para ti tiene
    /// un mes sin nada encima (<see cref="Base"/>), lo que se lleva cada cosa de tu vida (la pega,
    /// el colegio, los hijos chicos, la casa: <see cref="Causes"/>) y el tope. Lo que lo devuelve
    /// son los servicios que pagas cada mes con <c>"aporta": {"tiempo_libre": n}</c> (súper a
    /// domicilio, ayuda en la casa, jardín). El tiempo dice cuántas cosas haces; la energía,
    /// qué tan bien te salen.
    /// </summary>
    public sealed class FreeTimeDefinition
    {
        /// <summary>Los tiempos libres de un mes sin pega, sin estudios, sin casa ni hijos a cargo.</summary>
        [JsonProperty("base", Required = Required.Always)]
        public int Base { get; set; }

        /// <summary>Lo más que se puede tener en un mes, aunque pagues todo lo que lo devuelve.</summary>
        [JsonProperty("tope", Required = Required.Always)]
        public int Max { get; set; }

        /// <summary>Lo menos: siempre queda algo para ti, aunque la vida esté llena.</summary>
        [JsonProperty("minimo")]
        public int Min { get; set; } = 1;

        /// <summary>Lo que se lleva tiempo libre, en el orden en que se muestra.</summary>
        [JsonProperty("causas")]
        public List<FreeTimeCauseDefinition> Causes { get; set; } = new List<FreeTimeCauseDefinition>();
    }
}
