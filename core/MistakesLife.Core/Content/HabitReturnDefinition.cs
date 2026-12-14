using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// La costumbre que vuelve (idea 42 de Vida ágil, aprobada por Isaias el 10-12-2026, del "error que
    /// vuelve" del propio juego): lo que repites con alguien deja una semilla. Al elegir la opción por
    /// <see cref="Times"/>-ésima vez con la misma persona (tú o tu costumbre, da igual: es lo que haces
    /// siempre), se planta <see cref="SeedId"/> con esa persona de testigo. Pasa una sola vez.
    /// </summary>
    public sealed class HabitReturnDefinition
    {
        /// <summary>Desde cuántas veces la opción es una costumbre que deja huella (2 o más).</summary>
        [JsonProperty("veces", Required = Required.Always)]
        public int Times { get; set; }

        /// <summary>La semilla que se planta, por ejemplo "semilla.costumbre.amigo_nunca".</summary>
        [JsonProperty("semilla", Required = Required.Always)]
        public string SeedId { get; set; } = string.Empty;

        /// <summary>El efecto que la planta ("plantar('semilla.x', persona)"), armado al cargar.</summary>
        [JsonIgnore]
        public Effect? CompiledPlant { get; set; }
    }
}
