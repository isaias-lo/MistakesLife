using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo sale una acción en Tiempo libre (D16c-B2): en qué grupo va y con qué emoji. Una acción sin esto no sale ahí
    /// (conversar o hacer un regalo se eligen en la ventanita de la persona). Su nombre corto es la clave
    /// <c>id.corto</c> ("Cine").
    /// </summary>
    public sealed class LeisureDefinition
    {
        /// <summary>Los grupos, en el orden en que salen.</summary>
        public static readonly string[] Groups = { "salir", "deporte", "aprender", "casa" };

        [JsonProperty("grupo", Required = Required.Always)]
        public string Group { get; set; } = string.Empty;

        /// <summary>El emoji (su PNG va en Resources/Iconos de Unity).</summary>
        [JsonProperty("icono", Required = Required.Always)]
        public string Icon { get; set; } = string.Empty;
    }
}
