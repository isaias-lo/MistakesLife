using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un servicio que el jugador contrata y paga cada mes, como el plan del
    /// celular (lista "economia.servicios" de country.json). Nada se cobra si el
    /// jugador no lo contrató: elige una de sus opciones en un evento
    /// (jugador.contratar('servicio.celular.prepago')) y la puede cambiar o cancelar.
    /// </summary>
    public sealed class ServiceDefinition
    {
        /// <summary>Id que empieza con "servicio.", por ejemplo "servicio.celular".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Cuándo se cobra lo contratado (por ejemplo, solo si tiene celular). Si falta, siempre.</summary>
        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        /// <summary>Si se divide en dos cuando tiene pareja (como el internet de la casa).</summary>
        [JsonProperty("compartido")]
        public bool Shared { get; set; }

        /// <summary>
        /// Por cuántos se paga cada mes (por ejemplo, el colegio se paga por cada hijo en
        /// edad escolar: "jugador.hijos_en_casa_entre(4, 17)"). Si falta, una vez.
        /// Si da 0, ese mes no se cobra.
        /// </summary>
        [JsonProperty("cantidad")]
        public string? Quantity { get; set; }

        /// <summary>Los grupos del presupuesto donde se puede cambiar un servicio (la comida es la compra del súper).</summary>
        public static readonly string[] BudgetGroups = { "casa", "moverte", "tu" };

        /// <summary>
        /// En qué parte de tu presupuesto se ve y se cambia (D6-3b): <c>casa</c>, <c>moverte</c> o
        /// <c>tu</c>. Si falta, el presupuesto solo muestra lo que cuesta (se cambia en otra parte,
        /// como el colegio de los hijos en Estudios).
        /// </summary>
        [JsonProperty("presupuesto")]
        public string? BudgetGroup { get; set; }

        /// <summary>
        /// El emoji que lo reconoce de un vistazo en tu presupuesto (D15-3h2), siempre junto a su
        /// nombre. Unity lo dibuja con su imagen de Resources/Iconos. Opcional.
        /// </summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        [JsonProperty("opciones", Required = Required.Always)]
        public List<ServiceOptionDefinition> Options { get; set; } = new List<ServiceOptionDefinition>();

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        [JsonIgnore]
        public Expression? CompiledQuantity { get; set; }

        /// <summary>La opción con ese id, o null si este servicio no la tiene.</summary>
        public ServiceOptionDefinition? Option(string id) => Options.FirstOrDefault(o => o.Id == id);
    }
}
