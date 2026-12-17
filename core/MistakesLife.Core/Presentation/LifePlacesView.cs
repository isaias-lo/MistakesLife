using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu vida" entera, por lugares (16-12-2026): lo que quieres esta etapa (idea 58), tu tiempo libre del mes
    /// (idea 65) y los lugares con lo que puedes hacer en cada uno.
    /// </summary>
    public sealed class LifePlacesView
    {
        public LifePlacesView(IReadOnlyList<WishView> wishes, FreeTimeView? freeTime, IReadOnlyList<LifePlaceView> places)
        {
            Wishes = wishes;
            FreeTime = freeTime;
            Places = places;
        }

        /// <summary>Hasta dos deseos abiertos de tu etapa, primero los que persigues.</summary>
        public IReadOnlyList<WishView> Wishes { get; }

        public FreeTimeView? FreeTime { get; }

        /// <summary>Los lugares: primero los que tienen algo que hacer, al final los que tienen todo con candado.</summary>
        public IReadOnlyList<LifePlaceView> Places { get; }

        /// <summary>Cuántas cosas esperan en toda Tu vida (el número rojo del botón de abajo).</summary>
        public int Badge
        {
            get
            {
                int sum = 0;
                foreach (LifePlaceView place in Places)
                {
                    sum += place.Badge;
                }

                return sum;
            }
        }
    }
}
