using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu referencia del arrendatario que se fue (D7b-3b-2, idea 8): su cara, la pregunta y las tres
    /// respuestas (buena, tarde, mala), como la cita que verá el próximo dueño.
    /// </summary>
    public sealed class TenantReviewView
    {
        public int PersonId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        /// <summary>Las respuestas: valor (0 buena, 1 tarde, 2 mala) y la cita que verá el próximo dueño.</summary>
        public IReadOnlyList<HomeRentalOptionView> Options { get; set; } = new List<HomeRentalOptionView>();
    }
}
