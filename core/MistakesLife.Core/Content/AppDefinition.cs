using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Una app del celular (archivos de apps/ de un paquete), por ejemplo
    /// "app.instante". Su id es también la clave de su nombre en lang/. Las apps
    /// son parodias: nunca el nombre de una marca real.
    /// </summary>
    public sealed class AppDefinition
    {
        /// <summary>Id estable: <c>app.&lt;nombre&gt;</c>.</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Si viene instalada en todo celular nuevo (como el correo).</summary>
        [JsonProperty("de_fabrica")]
        public bool Preinstalled { get; set; }

        /// <summary>
        /// Vitrina (10-12-2026): la edad que pide la app para bajarla, como las apps reales
        /// (13 para redes y videos, 18 para citas e inversiones). 0 = sin edad.
        /// </summary>
        [JsonProperty("edad_minima")]
        public int MinAge { get; set; }

        /// <summary>
        /// Si la app revisa la edad de verdad (con tu carnet o tu cuenta del banco). Si no la
        /// revisa, un menor puede mentir su edad para bajarla, con sus riesgos.
        /// </summary>
        [JsonProperty("verifica_edad")]
        public bool VerifiesAge { get; set; }

        /// <summary>Lo que pide además de la edad: <c>cuenta</c> (una cuenta en el banco) o nada.</summary>
        [JsonProperty("requisito")]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>Si aparece en Vitrina para bajarla (las de fábrica, como el correo, no).</summary>
        [JsonProperty("en_vitrina")]
        public bool Listed { get; set; } = true;

        /// <summary>
        /// Apps del celular, PR 1 (27-12-2026): la categoría de la app en Vitrina ("tu_gente", "plata",
        /// "trabajo", "casa", "videos", "musica", "citas"), para las pastillas de Categorías. Su nombre
        /// va en la tabla de idioma con la clave "vitrina.categoria.&lt;categoría&gt;". Vacío si no tiene.
        /// </summary>
        [JsonProperty("categoria")]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Si es una app que usa tu gente (mensajes, fotos, videos, música): Vitrina muestra las
        /// caras de 2 o 3 personas de tu gente con edad para usarla y te la sugiere al cumplir la edad.
        /// </summary>
        [JsonProperty("de_tu_gente")]
        public bool Social { get; set; }

        /// <summary>
        /// Vitrina parte 3, idea 10 (12-12-2026): si borrarla es desconectarse de una red (fotos,
        /// videos). Quien la borra gana algo de ánimo y un tiempo libre al mes mientras no baje otra,
        /// como en el estudio de Allcott y otros (2020) al dejar Facebook cuatro semanas.
        /// </summary>
        [JsonProperty("desconecta")]
        public bool Disconnects { get; set; }

        /// <summary>
        /// Vitrina parte 3, idea 4 (12-12-2026): la app real que imita esta app falsa ("app.banco"). Una app
        /// falsa no está en el catálogo: aparece junto a la real, con el logo casi igual, mientras no tengas la
        /// real (como las apps falsas de bancos que avisa la CMF). Vacío en las apps de verdad.
        /// </summary>
        [JsonProperty("imita")]
        public string Imitates { get; set; } = string.Empty;

        /// <summary>Probabilidad de que la app falsa aparezca en Vitrina un año dado (estimación, ver SOURCES.md).</summary>
        [JsonProperty("probabilidad_anual")]
        public double FakeYearlyChance { get; set; }

        /// <summary>
        /// Idea 5: lo que la app pide al abrirla la primera vez (<c>ubicacion</c>, <c>contactos</c>, <c>fotos</c>),
        /// como los permisos de Android e iPhone. Vacío si no pide nada.
        /// </summary>
        [JsonProperty("permisos")]
        public List<string> Permissions { get; set; } = new List<string>();

        /// <summary>
        /// El logo de tu app en Tu vida (idea 14 de los logos, aprobada por Isaias el 07-12-2026): los
        /// comienzos de las claves del diario que pasan en esta app ("diario.flechazo."). Esas líneas
        /// llevan su sello en la línea de tu vida y en los capítulos.
        /// </summary>
        [JsonProperty("diario")]
        public List<string> JournalPrefixes { get; set; } = new List<string>();

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;
    }
}
