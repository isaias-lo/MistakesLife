using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "familia_al_nacer" de country.json: con quién nace un jugador y cuántos hermanos
    /// mayores tiene, según los datos reales del país (ver SOURCES.md del país). Si un país no
    /// lo trae, se nace como antes: con mamá y papá, sin hermanos.
    /// </summary>
    public sealed class BirthFamilyDefinition
    {
        /// <summary>Las claves que acepta "con_quien".</summary>
        public static readonly IReadOnlyList<string> HomeKeys = new[] { Both, MotherOnly, FatherOnly, Relatives, Residence };

        /// <summary>Con su mamá y su papá, que viven juntos.</summary>
        public const string Both = "ambos";

        /// <summary>Solo con su mamá.</summary>
        public const string MotherOnly = "solo_mama";

        /// <summary>Solo con su papá.</summary>
        public const string FatherOnly = "solo_papa";

        /// <summary>Sin sus papás, con su familia (abuela, tía) como familia de acogida.</summary>
        public const string Relatives = "familia";

        /// <summary>En una residencia del Estado.</summary>
        public const string Residence = "residencia";

        /// <summary>
        /// Peso de cada forma de nacer (por ejemplo, por cada diez mil nacimientos). Las claves
        /// son las de <see cref="HomeKeys"/>; una que falte pesa 0.
        /// </summary>
        [JsonProperty("con_quien")]
        public Dictionary<string, int> Homes { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// De quienes nacen sin su papá en la casa (solo con su mamá, con su familia o en una
        /// residencia), qué parte no tiene papá reconocido: lleva los apellidos de su mamá.
        /// </summary>
        [JsonProperty("papa_no_reconoce")]
        public double FatherUnknown { get; set; }

        /// <summary>
        /// De quienes viven con su mamá o su papá, qué parte vive en la casa de sus abuelos
        /// (allegados).
        /// </summary>
        [JsonProperty("con_abuelos")]
        public double WithGrandparents { get; set; }

        /// <summary>
        /// Peso de tener 0, 1, 2, 3... hermanos mayores (la última posición es "tantos o más"
        /// y se queda en ese número). Los menores llegan después, si sus papás tienen más hijos.
        /// </summary>
        [JsonProperty("hermanos_mayores")]
        public List<int> OlderSiblings { get; set; } = new List<int>();

        /// <summary>Años mínimos entre un hermano y el siguiente.</summary>
        [JsonProperty("anos_entre_hermanos_min")]
        public int SiblingGapMin { get; set; } = 2;

        /// <summary>Años máximos entre un hermano y el siguiente.</summary>
        [JsonProperty("anos_entre_hermanos_max")]
        public int SiblingGapMax { get; set; } = 6;

        /// <summary>
        /// Cuando tu mamá o tu papá empieza con una pareja nueva, qué parte de esas parejas trae
        /// hijos de antes (tus hermanastros). 0 si el país no lo trae.
        /// </summary>
        [JsonProperty("pareja_con_hijos")]
        public double PartnerWithChildren { get; set; }

        /// <summary>Peso de que la pareja nueva traiga 1, 2, 3... hijos (la primera posición es 1). Si falta, trae uno.</summary>
        [JsonProperty("hijos_de_la_pareja")]
        public List<int> PartnerChildren { get; set; } = new List<int>();
    }
}
