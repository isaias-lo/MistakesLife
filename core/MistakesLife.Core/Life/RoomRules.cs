using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Con quién compartes pieza en la casa de tu familia (pantallas de tu familia, boceto 5 "tu pieza en 3D",
    /// aprobado por Isaias el 21-12-2026). No se inventa nada: la casa es la de las familias de tu comuna con el
    /// nivel de tu hogar ("casa_familia" del país) con sus dormitorios reales del aviso, y la gente es la que vive
    /// contigo (<see cref="HouseholdRules.LivingWith"/>). Los grandes duermen primero: cada pareja en una pieza y
    /// cada adulto solo en otra; las piezas que quedan son para ti y tus hermanos de la casa, que se reparten de a
    /// los más cercanos en edad. Si no queda ninguna, los niños duermen juntos.
    /// </summary>
    public static class RoomRules
    {
        /// <summary>
        /// La vivienda de tu familia mientras vives con ella (la misma que se ve en tu casa), o null si ya vives por
        /// tu cuenta o el país no la tiene.
        /// </summary>
        public static HousingTypeDefinition? FamilyHome(ContentDatabase content, Character player)
        {
            if (HouseholdRules.LivesOnOwn(player) || player.Residence == null)
            {
                return null;
            }

            CommuneDefinition? commune = ListingRules.Commune(content, player, player.Residence.CommuneId);
            string? type = commune?.FamilyHomeFor(player.HouseholdLevel);
            return type == null ? null : HousingRules.RulesFor(content, player)?.Type(type);
        }

        /// <summary>Tus hermanos de la casa que duermen en tu pieza, del mayor al menor (vacío si tienes pieza propia).</summary>
        public static IReadOnlyList<Character> SharesRoomWith(World world, ContentDatabase content, Character player)
        {
            HousingTypeDefinition? home = FamilyHome(content, player);
            if (home == null)
            {
                return Array.Empty<Character>();
            }

            IReadOnlyList<Character> household = HouseholdRules.LivingWith(world, player);
            var siblings = new HashSet<int>(SiblingRules.All(world, player).Select(s => s.Id));
            List<Character> kids = household.Where(p => siblings.Contains(p.Id)).Append(player)
                .OrderBy(p => p.BirthDate.TotalWeeks).ToList();
            if (kids.Count == 1)
            {
                return Array.Empty<Character>();
            }

            int adultRooms = AdultRooms(world, household.Where(p => !siblings.Contains(p.Id)).ToList());
            int kidRooms = home.Bedrooms - adultRooms;
            if (kidRooms >= kids.Count)
            {
                return Array.Empty<Character>();
            }

            if (kidRooms <= 1)
            {
                return kids.Where(k => k.Id != player.Id).ToList();
            }

            // Se reparten en grupos seguidos por edad, lo más parejos posible: los primeros grupos llevan uno más.
            int index = kids.FindIndex(k => k.Id == player.Id);
            int start = 0;
            for (int room = 0; room < kidRooms; room++)
            {
                int size = (kids.Count / kidRooms) + (room < kids.Count % kidRooms ? 1 : 0);
                if (index < start + size)
                {
                    return kids.Skip(start).Take(size).Where(k => k.Id != player.Id).ToList();
                }

                start += size;
            }

            return Array.Empty<Character>();
        }

        /// <summary>Si comparte pieza con alguno de sus hermanos.</summary>
        public static bool SharesRoom(World world, ContentDatabase content, Character player) =>
            SharesRoomWith(world, content, player).Count > 0;

        /// <summary>Cuántas piezas usan los grandes de la casa: una por pareja y una por cada adulto sin su pareja en la casa.</summary>
        private static int AdultRooms(World world, IReadOnlyList<Character> adults)
        {
            var counted = new HashSet<int>();
            int rooms = 0;
            foreach (Character adult in adults)
            {
                if (counted.Contains(adult.Id))
                {
                    continue;
                }

                counted.Add(adult.Id);
                if (adult.PartnerId.HasValue && adults.Any(a => a.Id == adult.PartnerId.Value))
                {
                    counted.Add(adult.PartnerId.Value);
                }

                rooms++;
            }

            return rooms;
        }
    }
}
