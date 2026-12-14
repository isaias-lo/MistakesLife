using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una foto que el jugador puede subir a Instante (archivos de instante/ de un paquete), por
    /// ejemplo "foto.titulo". Su id es la clave del texto que dice qué se ve en la foto. Regla "nada
    /// se inventa": la foto nace de algo que le pasó al jugador ("al_anotar": una línea de su
    /// diario), y el jugador decide si la sube, con cuál de los "textos" y quién la ve. Si
    /// "pesa_en_entrevista", es de las fotos que una empresa mira con malos ojos cuando revisa
    /// tus redes antes de contratarte (una fiesta, por ejemplo). Ver <see cref="Devices.InstanteSystem"/>.
    /// </summary>
    public sealed class InstantPhotoDefinition
    {
        /// <summary>Cuántos textos tiene cada foto para elegir (además de subirla sin texto).</summary>
        public const int Captions = 3;

        /// <summary>Id estable: <c>foto.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Líneas del diario del jugador que dejan esta foto lista para subir.</summary>
        [JsonProperty("al_anotar")]
        public List<string> OnJournal { get; set; } = new List<string>();

        /// <summary>Las claves de los textos que el jugador puede escribirle (exactamente <see cref="Captions"/>).</summary>
        [JsonProperty("textos")]
        public List<string> CaptionKeys { get; set; } = new List<string>();

        /// <summary>Si una empresa que revisa tus redes la ve con malos ojos (cuando la ven "Todos").</summary>
        [JsonProperty("pesa_en_entrevista")]
        public bool WeighsOnHiring { get; set; }

        /// <summary>
        /// Dónde se sacó (un lugar de los momentos, "lugar.bar"), o null. Con lugar, la foto se ve en 3D:
        /// ese lugar contigo y tu amigo más cercano (D8-E2d-2, la foto del carrete).
        /// </summary>
        [JsonProperty("lugar")]
        public string? Place { get; set; }

        /// <summary>
        /// Lo que comenta cada quien que le da me gusta, por su rol contigo ("madre", "amigo", "pareja"):
        /// la clave del texto. Quien no tiene comentario solo da me gusta.
        /// </summary>
        [JsonProperty("comentarios")]
        public Dictionary<string, string> Comments { get; set; } = new Dictionary<string, string>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
