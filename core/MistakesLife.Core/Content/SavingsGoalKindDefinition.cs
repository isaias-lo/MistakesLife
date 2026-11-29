using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una meta de "economia.bancos.ahorro.metas" (D6-3c): para qué ahorras, cuánto suele hacer
    /// falta y dónde conviene guardarlo. El monto es de la vida real (tres sueldos para una
    /// emergencia, el pie de un departamento, un viaje).
    /// </summary>
    public sealed class SavingsGoalKindDefinition
    {
        /// <summary>Id de la meta (meta.emergencia). Su nombre y su explicación van en la tabla de idioma.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>La meta en sueldos líquidos tuyos (3 = tres sueldos), o 0 si es un monto fijo.</summary>
        [JsonProperty("sueldos")]
        public double Salaries { get; set; }

        /// <summary>La meta como monto fijo, en dinero de los paquetes (si no va en sueldos). 0 = sin monto (ahorro libre).</summary>
        [JsonProperty("monto")]
        public decimal Amount { get; set; }

        /// <summary>Dónde conviene guardarla (id de un producto), lo que se propone al abrirla.</summary>
        [JsonProperty("producto", Required = Required.Always)]
        public string Product { get; set; } = string.Empty;
    }
}
