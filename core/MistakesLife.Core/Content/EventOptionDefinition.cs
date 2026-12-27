using System.Collections.Generic;
using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Una opción de un evento: lo que puede elegir el jugador.</summary>
    public sealed class EventOptionDefinition
    {
        /// <summary>Clave del texto que ve el jugador, por ejemplo "opcion.reconocer_error".</summary>
        [JsonProperty("texto", Required = Required.Always)]
        public string TextKey { get; set; } = string.Empty;

        /// <summary>Si no se cumple, la opción no aparece. Opcional.</summary>
        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        /// <summary>
        /// Qué tan atractiva es esta opción para el personaje, como un número (0 o más).
        /// La usan los personajes que deciden solos (el simulador y, más adelante, los
        /// personajes del mundo). Por ejemplo "jugador.responsabilidad". Si falta, vale 50.
        /// </summary>
        [JsonProperty("tendencia")]
        public string? Tendency { get; set; }

        /// <summary>
        /// Qué es esta opción para las reglas propias del jugador, cuando el evento tiene
        /// grupo ("regla" del evento): por ejemplo "estudiar". Opciones de eventos distintos
        /// del mismo grupo con el mismo valor son "lo mismo" ("si hay prueba, estudio").
        /// Si falta, la opción se reconoce por su texto.
        /// </summary>
        [JsonProperty("regla")]
        public string? RuleChoice { get; set; }

        /// <summary>Cómo reconoce una regla propia a esta opción.</summary>
        [JsonIgnore]
        public string RuleKey => RuleChoice ?? TextKey;

        /// <summary>
        /// Si esta opción corre contra el tiempo (tratarse, repactar antes del embargo): la
        /// pantalla la marca con borde rojo y la palabra "urgente". Solo cambia cómo se ve.
        /// </summary>
        [JsonProperty("urgente")]
        public bool Urgent { get; set; }

        /// <summary>
        /// El dibujo de la opción en la carta del momento (un emoji, por ejemplo "🎉"). Solo
        /// acompaña: el nombre de la opción siempre va escrito al lado. Opcional.
        /// </summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        /// <summary>
        /// La costumbre que vuelve (idea 42 de Vida ágil): si el jugador elige esta opción las veces que
        /// dice, con la misma persona, se planta esa semilla y años después vuelve como momento. Opcional.
        /// </summary>
        [JsonProperty("costumbre_vuelve")]
        public HabitReturnDefinition? HabitReturn { get; set; }

        /// <summary>
        /// Los momentos que pueden venir justo después, en el mismo minuto, si el jugador elige esta opción:
        /// se abre el primero cuyas condiciones se cumplan, con la misma persona (JD2a: elegir el anillo, cómo,
        /// dónde y la respuesta). Un momento que está en algún "sigue" nunca llega solo. Opcional.
        /// </summary>
        [JsonProperty("sigue")]
        public List<string> Next { get; set; } = new List<string>();

        [JsonProperty("efectos")]
        public List<string> Effects { get; set; } = new List<string>();

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledTendency { get; set; }

        [JsonIgnore]
        public List<Effect> CompiledEffects { get; } = new List<Effect>();
    }
}
