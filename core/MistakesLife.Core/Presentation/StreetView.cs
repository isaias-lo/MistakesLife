using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La calle de tu comuna lista para dibujar en la escena del barrio (D7a-5d): los modelos de tu
    /// vereda con el tuyo marcado, lo que hay al frente, los árboles, la ciclovía y el fondo.
    /// </summary>
    public sealed class StreetView
    {
        public StreetView(IReadOnlyList<string> houses, int playerHouse, IReadOnlyList<string> front, int trees, bool bikeLane, string? backdrop)
        {
            Houses = houses;
            PlayerHouse = playerHouse;
            Front = front;
            Trees = trees;
            BikeLane = bikeLane;
            Backdrop = backdrop;
        }

        /// <summary>Las casas y edificios de tu vereda, de izquierda a derecha (ids de modelos).</summary>
        public IReadOnlyList<string> Houses { get; }

        /// <summary>Cuál de <see cref="Houses"/> es la tuya, contando desde 0.</summary>
        public int PlayerHouse { get; }

        /// <summary>Lo que hay en la vereda del frente, después del colegio.</summary>
        public IReadOnlyList<string> Front { get; }

        public int Trees { get; }

        public bool BikeLane { get; }

        /// <summary>Lo que se ve al fondo (la cordillera), o null.</summary>
        public string? Backdrop { get; }

        /// <summary>Resumen corto para saber si la calle cambió y hay que volver a dibujarla.</summary>
        public string Signature => string.Join(",", Houses) + "#" + PlayerHouse + "#" + string.Join(",", Front) + "#" + Trees + (BikeLane ? "#ciclovia" : string.Empty) + "#" + Backdrop;

        /// <summary>
        /// La calle de esa comuna, o null si el paquete no la describe (se dibuja la calle de siempre).
        /// Con <paramref name="ownHouseId"/> (la vivienda con aviso que arriendas), tu casa es esa.
        /// </summary>
        public static StreetView? For(CommuneDefinition? commune, string? ownHouseId)
        {
            CommuneStreetDefinition? street = commune?.Street;
            if (street == null || street.Houses.Count == 0)
            {
                return null;
            }

            List<string> houses = street.Houses.ToList();
            int own = Math.Max(0, Math.Min(houses.Count - 1, street.PlayerHouse));
            if (!string.IsNullOrEmpty(ownHouseId))
            {
                houses[own] = ownHouseId!;
            }

            return new StreetView(houses, own, street.Front.ToList(), street.Trees, street.BikeLane, street.Backdrop);
        }
    }
}
