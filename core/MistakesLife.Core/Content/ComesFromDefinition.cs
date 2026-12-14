using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// De dónde nace un momento (el bloque "viene_de" de un evento, ley de Isaias del 11-12-2026:
    /// las decisiones son consecuencia de lo que hiciste en los módulos). El momento solo puede pasar
    /// si el jugador hizo antes una de estas cosas, y la carta lo muestra ("Viene de: subiste tus
    /// fotos de vacaciones · marzo").
    /// </summary>
    public sealed class ComesFromDefinition
    {
        /// <summary>Prefijo de una foto de Instante que el jugador subió para "Todos" ("foto.vacaciones").</summary>
        public const string PhotoPrefix = "foto.";

        /// <summary>Un match de Flechazo con quien conversas y todavía no se conocen en persona.</summary>
        public const string FlechazoMatch = "flechazo.match";

        /// <summary>
        /// Lo que tuvo que pasar antes, cualquiera de estas cosas: una línea del diario del jugador
        /// ("diario.deudas.moroso"), una foto de Instante subida para "Todos" ("foto.vacaciones") o
        /// <see cref="FlechazoMatch"/>.
        /// </summary>
        [JsonProperty("de", Required = Required.Always)]
        public List<string> Sources { get; set; } = new List<string>();

        /// <summary>Cuántos meses tienen que pasar como mínimo desde eso (0: puede ser al tiro).</summary>
        [JsonProperty("desde_meses")]
        public int FromMonths { get; set; }

        /// <summary>Hasta cuántos meses después puede volver; más tarde ya se olvidó.</summary>
        [JsonProperty("hasta_meses")]
        public int ToMonths { get; set; } = 24;
    }
}
