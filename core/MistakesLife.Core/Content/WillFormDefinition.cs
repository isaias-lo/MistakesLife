using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Una forma de hacer el testamento ("economia.herencia.testamento.formas").</summary>
    public sealed class WillFormDefinition
    {
        /// <summary>"notaria", "escribano" u "olografo".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Lo que cuesta, en dinero de los paquetes (se ajusta por la inflación del juego). 0 si es gratis.</summary>
        [JsonProperty("costo")]
        public decimal Cost { get; set; }

        /// <summary>Si se firma en tu casa (de puño y letra) en vez de en la notaría o escribanía.</summary>
        [JsonProperty("en_casa")]
        public bool AtHome { get; set; }
    }
}
