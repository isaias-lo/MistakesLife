using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un diagnóstico que puede quedar escrito en la ficha médica (archivos de salud/ de un
    /// paquete, D8-1): la hipertensión, la diabetes, un cáncer. Su id es la clave de su nombre en
    /// lang/ y <c>id.descripcion</c> la de una línea que lo explica. Lo anota un evento con
    /// <c>jugador.anotar_ficha('diagnostico.hipertension')</c>, siempre después de que el médico lo dice.
    /// </summary>
    public sealed class DiagnosisDefinition
    {
        /// <summary>Id estable: <c>diagnostico.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// La marca que los eventos ya ponen con ese diagnóstico ("hipertension"): las vidas que
        /// lo tenían antes de existir la ficha lo muestran igual, sin fecha.
        /// </summary>
        [JsonProperty("marca", Required = Required.Always)]
        public string Flag { get; set; } = string.Empty;

        /// <summary>
        /// El remedio que se receta con el tratamiento (<c>remedio.&lt;nombre&gt;</c>, con su texto en
        /// lang/ y <c>id.dosis</c>), o null si el tratamiento no es un remedio diario (un cáncer).
        /// </summary>
        [JsonProperty("remedio")]
        public string? Medicine { get; set; }

        /// <summary>
        /// Una enfermedad que va y viene (un resfrío, un lumbago): cada vez que el médico la dice
        /// queda una línea nueva en la ficha. Las crónicas (la hipertensión) se anotan una vez.
        /// </summary>
        [JsonProperty("agudo")]
        public bool Acute { get; set; }

        /// <summary>
        /// Lo de la vida del jugador que sube su riesgo (cargar peso, el invierno, las deudas). El
        /// evento que la trae lo usa con <c>jugador.riesgo_enfermedad('diagnostico.x')</c> y el
        /// médico las nombra al decir el diagnóstico.
        /// </summary>
        [JsonProperty("causas")]
        public List<DiagnosisCauseDefinition> Causes { get; set; } = new List<DiagnosisCauseDefinition>();

        /// <summary>Qué pasa si se deja pasar (B3), o null si no se puede dejar pasar con <c>jugador.dejar_pasar</c>.</summary>
        [JsonProperty("sin_tratar")]
        public UntreatedDefinition? Untreated { get; set; }

        /// <summary>El riesgo que crece con la edad, según el dato oficial de cada país (el cáncer), o null.</summary>
        [JsonProperty("riesgo_edad")]
        public AgeRiskDefinition? AgeRisk { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
