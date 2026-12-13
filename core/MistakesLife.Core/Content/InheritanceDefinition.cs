using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.herencia" de country.json: qué pasa con el dinero y las
    /// deudas de alguien cuando muere, según la ley del país.
    /// </summary>
    public sealed class InheritanceDefinition
    {
        /// <summary>
        /// Si los herederos responden por las deudas solo hasta lo que heredan
        /// ("beneficio de inventario"): si las deudas son más que los bienes, no
        /// heredan nada pero tampoco pagan. Si es false, pagan su parte de lo que falta.
        /// </summary>
        [JsonProperty("beneficio_inventario")]
        public bool LimitedToEstate { get; set; } = true;

        /// <summary>
        /// Cuántas partes de un hijo recibe la pareja (en Chile, el cónyuge recibe
        /// el doble que cada hijo: 2).
        /// </summary>
        [JsonProperty("porciones_pareja")]
        public double PartnerShares { get; set; } = 1;

        /// <summary>
        /// Si hay que hacer un trámite para recibir lo heredado (la posesión efectiva en
        /// Chile): lo que se hereda queda pendiente hasta que un evento lo entregue. Las
        /// deudas que se heredan se cobran igual.
        /// </summary>
        [JsonProperty("posesion_efectiva")]
        public bool NeedsProceedings { get; set; }

        /// <summary>
        /// La parte de los bienes que quien muere puede dejarle a quien quiera con un testamento (Chile: la
        /// cuarta de libre disposición, 0,25; Argentina: un tercio con hijos, CCyC art. 2445). Sin testamento
        /// todo se reparte como dice la ley.
        /// </summary>
        [JsonProperty("libre_disposicion")]
        public double FreePortion { get; set; }

        /// <summary>
        /// La parte que el testamento puede repartir solo entre los hijos, nietos o la pareja (Chile: la
        /// cuarta de mejoras, 0,25). 0 si el país no la tiene.
        /// </summary>
        [JsonProperty("mejoras")]
        public double Betterment { get; set; }

        /// <summary>
        /// Qué parte de la gente deja testamento, de 0 a 1. Quien lo deja le da la libre disposición (y
        /// las mejoras) al hijo o nieto que más quiere: así "te elige".
        /// </summary>
        [JsonProperty("con_testamento")]
        public double WillShare { get; set; }

        /// <summary>
        /// Qué parte de la gente es dueña de su casa según la edad, de menor a mayor edad. Vacía: la gente
        /// que nadie juega no deja casa.
        /// </summary>
        [JsonProperty("casa_propia")]
        public List<HomeOwnershipDefinition> HomeOwnership { get; set; } = new List<HomeOwnershipDefinition>();

        /// <summary>Qué parte de la gente de esa edad es dueña de su casa (0 si ningún tramo la alcanza).</summary>
        public double HomeOwnershipAt(int age) =>
            HomeOwnership.Where(h => h.FromAge <= age).OrderBy(h => h.FromAge).Select(h => h.Probability).LastOrDefault();

        /// <summary>Cómo hace su testamento el jugador (idea 18), o null si el país no lo tiene todavía.</summary>
        [JsonProperty("testamento")]
        public WillDefinition? Will { get; set; }

        /// <summary>Lo que el testamento puede dejarle al elegido: la libre disposición más las mejoras.</summary>
        public double WillPortion => FreePortion + Betterment;
    }
}
