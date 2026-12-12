using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Lo que tienen en común las opciones de los gastos del mes que elige el jugador (un
    /// servicio, como el plan del celular, o la compra del súper): además de su precio, lo que
    /// le dan y lo que le quitan mientras las paga (D6-3, "qué ganas y qué pierdes"). Por
    /// ejemplo, cuidar la luz y el gas deja pasar frío en invierno: menos energía.
    /// </summary>
    public abstract class HouseholdChoiceDefinition
    {
        /// <summary>
        /// Lo que puede mover una opción: lo mismo que el horario (ver <see cref="ActivityDefinition"/>)
        /// y el tiempo libre que te devuelve al mes (12-12-2026: súper a domicilio, ayuda en la casa).
        /// </summary>
        public static readonly string[] Contributions = { "animo", "mente", "salud", "energia", "carino", "tiempo_libre" };

        /// <summary>Lo máximo que una opción puede mover, para arriba o para abajo (como un bloque del horario).</summary>
        public const int MaxContribution = 3;

        /// <summary>
        /// Cuánto mueve mientras la paga, de -3 a 3, igual que un bloque del horario:
        /// <c>animo</c>, <c>mente</c>, <c>salud</c>, <c>energia</c>, <c>carino</c> (con sus amistades) y
        /// <c>tiempo_libre</c> (tiempos libres que te devuelve cada mes).
        /// </summary>
        [JsonProperty("aporta")]
        public Dictionary<string, int> Contributes { get; set; } = new Dictionary<string, int>();

        /// <summary>Si no está vacío, solo aporta en esos meses (de 1 a 12): por ejemplo, el frío en invierno.</summary>
        [JsonProperty("meses")]
        public List<int> Months { get; set; } = new List<int>();

        /// <summary>Lo que mueve en ese mes (0 si no mueve eso o si no es uno de sus meses).</summary>
        public int Contribution(string key, int month) =>
            (Months.Count == 0 || Months.Contains(month)) && Contributes.TryGetValue(key, out int value) ? value : 0;
    }
}
