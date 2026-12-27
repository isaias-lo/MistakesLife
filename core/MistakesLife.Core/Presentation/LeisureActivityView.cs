using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una actividad de Tiempo libre como ícono: qué es y cuánto cuesta (D16c-B2). Para elegir basta el ícono; el 3D sale al ir.</summary>
    public sealed class LeisureActivityView
    {
        public LeisureActivityView(string id, string icon, string label, string price, int freeTimeCost, bool canAfford)
        {
            Id = id;
            Icon = icon;
            Label = label;
            Price = price;
            FreeTimeCost = freeTimeCost;
            CanAfford = canAfford;
        }

        /// <summary>El id de la acción.</summary>
        public string Id { get; }

        /// <summary>Su emoji.</summary>
        public string Icon { get; }

        /// <summary>"Cine".</summary>
        public string Label { get; }

        /// <summary>"$6.000", "Gratis" o "Lo paga tu casa".</summary>
        public string Price { get; }

        public int FreeTimeCost { get; }

        public bool CanAfford { get; }

        /// <summary>Por qué no se puede ahora; null si se puede.</summary>
        public string? Blocked { get; set; }

        /// <summary>"Descansar un rato": su nombre completo, para confirmarla.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Para qué sirve, en una línea.</summary>
        public string Why { get; set; } = string.Empty;

        /// <summary>Lo que cambia al hacerla.</summary>
        public IReadOnlyList<ChangeView> Gives { get; set; } = Array.Empty<ChangeView>();

        /// <summary>El lugar del barrio, para elegir con quién vas; null si se hace al tiro (descansar, leer).</summary>
        public OutingOfferView? Outing { get; set; }
    }
}
