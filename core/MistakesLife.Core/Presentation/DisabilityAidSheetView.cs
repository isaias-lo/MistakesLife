using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La hoja de una ayuda técnica (D8-3b parte 3, boceto B): cómo conseguirla (nueva, usada o con la
    /// ayuda del Estado), cuánto pesa en tu mes y en qué va si ya la pediste.
    /// </summary>
    public sealed class DisabilityAidSheetView
    {
        public DisabilityAidSheetView(string id, string name, string detail, IReadOnlyList<DisabilityAidWayView> ways, string weight, string status,
            IReadOnlyList<string> requirements)
        {
            Id = id;
            Name = name;
            Detail = detail;
            Ways = ways;
            Weight = weight;
            Status = status;
            Requirements = requirements;
        }

        public string Id { get; }

        public string Name { get; }

        public string Detail { get; }

        public IReadOnlyList<DisabilityAidWayView> Ways { get; }

        /// <summary>"Con lo que ganas al mes ($680.000), la nueva es el 16 % de un mes", o vacío.</summary>
        public string Weight { get; }

        /// <summary>En qué va ("Postulas en marzo", "Te la rechazaron: tus ingresos..."), o vacío.</summary>
        public string Status { get; }

        /// <summary>Los requisitos de la ayuda del Estado, con ✓ o ✗ (vacío si no la financia).</summary>
        public IReadOnlyList<string> Requirements { get; }
    }
}
