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

        /// <summary>Si se puede bajar ya.</summary>
        public bool CanDownload => Status == AppStoreStatus.Available;
    }
}
