using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo se cuenta en "Tus 17 años" algo que pasó en la infancia (carpeta infancia/): un título corto
    /// y una frase. Sale de una línea del diario (<c>diario.familia.separacion_papas</c>) o de una
    /// semilla (<c>semilla.compartio_juguete</c>), que además tiene cómo se cuenta cuando vuelve.
    /// Solo dice cómo se cuenta: que haya pasado lo dice siempre la simulación.
    /// </summary>
    public sealed class ChildhoodMemoryDefinition
    {
        public const string Mother = "madre";
        public const string Father = "padre";
        public const string Parents = "padres";
        public const string Sibling = "hermano";

        /// <summary>De quién puede salir la cara que acompaña al recuerdo.</summary>
        public static readonly IReadOnlyList<string> PeopleKinds = new[] { Mother, Father, Parents, Sibling };

        /// <summary>La línea del diario o la semilla que cuenta.</summary>
        [JsonProperty("de", Required = Required.Always)]
        public string Source { get; set; } = string.Empty;

        /// <summary>La clave del título ("Prestaste tu autito"). Puede usar {persona}.</summary>
        [JsonProperty("titulo", Required = Required.Always)]
        public string TitleKey { get; set; } = string.Empty;

        /// <summary>La clave de la frase, si el título no basta.</summary>
        [JsonProperty("linea")]
        public string? LineKey { get; set; }

        /// <summary>Solo en una semilla: el título de cuando vuelve ("El niño del autito te reconoció").</summary>
        [JsonProperty("vuelve")]
        public string? BackTitleKey { get; set; }

        /// <summary>Solo en una semilla: la frase de cuando vuelve.</summary>
        [JsonProperty("vuelve_linea")]
        public string? BackLineKey { get; set; }

        /// <summary>Con quién fue, si el momento no lo dice: madre, padre, padres o hermano (el que nació ese año).</summary>
        [JsonProperty("con")]
        public string? With { get; set; }

        /// <summary>Con quién fue cuando volvió.</summary>
        [JsonProperty("vuelve_con")]
        public string? BackWith { get; set; }

        /// <summary>Si, cuando el momento no dice su lugar, la foto es en tu casa.</summary>
        [JsonProperty("en_casa")]
        public bool AtHome { get; set; }

        /// <summary>Un objeto 3D que acompaña tu foto cuando el momento no tiene un lugar que mostrar ("escena.casa.juguetes").</summary>
        [JsonProperty("objeto")]
        public string? ObjectId { get; set; }

        /// <summary>El objeto de cuando volvió.</summary>
        [JsonProperty("vuelve_objeto")]
        public string? BackObjectId { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        [JsonIgnore]
        public bool IsSeed => Source.StartsWith("semilla.", StringComparison.Ordinal);
    }
}
