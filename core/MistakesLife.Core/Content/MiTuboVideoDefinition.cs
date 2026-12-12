using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un video de un canal de MiTubo de alguien que no conoces. Su id es la clave de su título.</summary>
    public sealed class MiTuboVideoDefinition
    {
        /// <summary>Id estable: <c>mitubo.video.&lt;canal&gt;.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Cuánto dura, en minutos (los cortos duran menos de 1: van con 1).</summary>
        [JsonProperty("minutos")]
        public int Minutes { get; set; } = 10;

        /// <summary>Cuántas vistas tiene.</summary>
        [JsonProperty("vistas")]
        public int Views { get; set; }

        /// <summary>Si es un corto (video vertical de menos de un minuto).</summary>
        [JsonProperty("corto")]
        public bool IsShort { get; set; }
    }
}
