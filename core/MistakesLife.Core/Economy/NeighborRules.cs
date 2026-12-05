using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Tus vecinos (D7a-5c): cuando arriendas, al lado vive gente con nombre, de la misma comuna.
    /// Son personas del mundo como cualquier otra (envejecen, trabajan, pueden morir) y quedan
    /// como conocidos tuyos, sin lazo: de ahí avanza el jugador con los momentos del barrio.
    /// Si te cambias de casa dejan de ser tus vecinos, pero los sigues conociendo.
    /// </summary>
    public static class NeighborRules
    {
        /// <summary>Con cuántos vecinos con nombre llegas a vivir.</summary>
        public const int Count = 2;

        /// <summary>Edad del vecino más joven y del mayor que te puede tocar (adultos de cualquier edad).</summary>
        public const int MinAge = 22;

        public const int MaxAge = 78;

        /// <summary>La marca que lleva quien es vecino de esa persona (va en el vecino, así se guarda sola).</summary>
        public static string Flag(Character character) => "vecino_de." + (character ?? throw new ArgumentNullException(nameof(character))).Id;

        /// <summary>Los vecinos vivos de esa persona mientras arrienda o vive en su casa propia, en el orden en que llegaron al mundo.</summary>
        public static IReadOnlyList<Character> Neighbors(World world, Character character)
        {
            if (character.Lease == null && character.Home?.LivesThere != true)
            {
                return Array.Empty<Character>();
            }

            string flag = Flag(character);
            return world.Characters.Where(c => c.IsAlive && c.Id != character.Id && c.HasFlag(flag)).OrderBy(c => c.Id).ToList();
        }

        /// <summary>
        /// Llegas a una casa nueva: los vecinos de antes dejan de serlo y conoces a los de ahora,
        /// gente de tu comuna con un hogar del nivel de esa comuna. Solo para quien se juega.
        /// </summary>
        public static void MoveIn(World world, ContentDatabase content, Character character)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            // Solo quien se juega tiene vecinos con nombre: el mundo no se llena de vecinos de los demás.
            if (character.Id != world.PlayerId)
            {
                return;
            }

            string flag = Flag(character);
            foreach (Character old in world.Characters.Where(c => c.HasFlag(flag)).ToList())
            {
                old.ClearFlag(flag);
            }

            if (character.Residence == null)
            {
                return;
            }

            CommuneDefinition? commune = ListingRules.Commune(content, character, character.Residence.CommuneId);
            int first = 0;
            if (character.Home?.LivesThere == true && character.Home.Purchase.NeighborAsked && HomeVisitRules.HouseNeighbor(world, character) is Character known)
            {
                // El vecino al que le preguntaste antes de comprar (D7b-2a-4) ahora es tu vecino de verdad.
                known.ClearFlag(HomeVisitRules.HouseNeighborFlag(character));
                known.SetFlag(flag);
                first = 1;
            }

            for (int i = first; i < Count; i++)
            {
                FamilyFactory.CreateNeighbor(world, content, character, commune, i).SetFlag(flag);
            }
        }
    }
}
