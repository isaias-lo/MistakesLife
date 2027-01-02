using System.Collections.Generic;
using MistakesLife.Core.Devices;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una app en Vitrina (parte 2, 13-12-2026): su ficha con lo que pide y si la puedes bajar.</summary>
    public sealed class VitrinaAppView
    {
        public VitrinaAppView(
            string appId,
            string name,
            string brand,
            string description,
            AppStoreStatus status,
            string statusLabel,
            string reason,
            IReadOnlyList<VitrinaRequirementView> requirements,
            IReadOnlyList<HomeMemberView> people,
            bool canLie,
            bool fromLife)
        {
            AppId = appId;
            Name = name;
            Brand = brand;
            Description = description;
            Status = status;
            StatusLabel = statusLabel;
            Reason = reason;
            Requirements = requirements;
            People = people;
            CanLie = canLie;
            FromLife = fromLife;
        }

        /// <summary>Si la sugiere tu vida (banco, búsqueda, casas, corredora): va arriba en "Para ti", grande.</summary>
        public bool FromLife { get; }

        /// <summary>Id de la app ("app.instante"): con él se dibuja su logo.</summary>
        public string AppId { get; }

        /// <summary>Su nombre, ya traducido (en la tienda sí se ve el nombre, como en una tienda real).</summary>
        public string Name { get; }

        /// <summary>La marca en tu país (para el logo de las apps que cambian por país, como el portal).</summary>
        public string Brand { get; }

        /// <summary>Qué es la app, en una línea.</summary>
        public string Description { get; }

        /// <summary>Si se puede bajar, ya la tienes o qué le falta.</summary>
        public AppStoreStatus Status { get; }

        /// <summary>"Bajar", "La tienes", "Desde los 13", "Pide cuenta en el banco".</summary>
        public string StatusLabel { get; }

        /// <summary>Por qué te la sugiere "Para ti" ("Tu banco te pidió bajarla"); vacío si no te la sugiere.</summary>
        public string Reason { get; }

        /// <summary>Lo que pide, con ✓ si ya lo cumples.</summary>
        public IReadOnlyList<VitrinaRequirementView> Requirements { get; }

        /// <summary>Hasta 3 personas de tu gente con edad para usarla (solo las caras, en círculo).</summary>
        public IReadOnlyList<HomeMemberView> People { get; }

        /// <summary>Si le falta edad y la app no la revisa: puede poner que nació antes (con sus riesgos).</summary>
        public bool CanLie { get; }

        /// <summary>
        /// Si se puede bajar ya, sin pedirle permiso a nadie. Con control parental se ve
        /// <see cref="NeedsPermission"/> en su lugar.
        /// </summary>
        public bool CanDownload => Status == AppStoreStatus.Available && !NeedsPermission;

        /// <summary>Si se puede borrar del celular (la tienes y no es de fábrica). Idea 10 de la parte 3.</summary>
        public bool CanUninstall { get; set; }

        /// <summary>Si se puede bajar, pero tu mamá o tu papá tiene que dar permiso (control parental, idea 7).</summary>
        public bool NeedsPermission { get; set; }

        /// <summary>Si ya te dijeron que no este año (se puede volver a pedir al cumplir otro).</summary>
        public bool Refused { get; set; }

        /// <summary>Quién da el permiso: "tu mamá" o "tu papá". Vacío si nadie te supervisa.</summary>
        public string Parent { get; set; } = string.Empty;

        /// <summary>"Tu celular tiene control parental: tu mamá aprueba lo que bajas hasta que cumplas 14." o cuándo volver a pedirla.</summary>
        public string ParentNote { get; set; } = string.Empty;

        /// <summary>Lo que cambia si la borras (si es una red: ánimo y un tiempo libre más, pero te enteras menos).</summary>
        public string UninstallNote { get; set; } = string.Empty;

        /// <summary>La app que imita, si es una app falsa casi igual (idea 4): "app.banco". Vacío si es de verdad.</summary>
        public string Imitates { get; set; } = string.Empty;

        /// <summary>Si es la app falsa: su logo se dibuja casi igual al de la que imita y bajarla abre la carta.</summary>
        public bool IsFake => Imitates.Length > 0;

        /// <summary>Qué permisos le diste ("Le diste tu ubicación, tus contactos y tus fotos"); vacío si no pide.</summary>
        public string PermissionsNote { get; set; } = string.Empty;

        /// <summary>Hasta dos reseñas de tu gente, de quienes tienen edad para usarla (idea 2).</summary>
        public System.Collections.Generic.IReadOnlyList<VitrinaReviewView> Reviews { get; set; } = System.Array.Empty<VitrinaReviewView>();

        /// <summary>La edad que pide la app (0 si no pide): agrupa "Cuando cumplas 18" en Vitrina.</summary>
        public int MinAge { get; set; }

        /// <summary>La categoría de la app ("plata"); vacía si no tiene (apps del celular, PR 1).</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>El nombre de su categoría para el jugador ("Plata").</summary>
        public string CategoryLabel { get; set; } = string.Empty;

        /// <summary>
        /// Las estrellas que le da tu gente: el promedio de sus reseñas, de 1 a 5, o 0 si nadie la ha
        /// reseñado (entonces no se muestran estrellas).
        /// </summary>
        public double Rating => Reviews.Count == 0 ? 0 : System.Linq.Enumerable.Average(Reviews, r => r.Stars);
    }
}
