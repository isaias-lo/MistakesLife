using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Qué hace cada persona de tu sala o tu aula cuando la miras (D16b). Sale de cómo es cada una y de lo que
    /// te pasa, no de un dado: la persona más aplicada levanta la mano, las aplicadas toman apuntes, las más
    /// sociables conversan, tu amistad te conversa a ti, y si viene una prueba tú escribes. Cambia una vez al mes
    /// y no gasta azar de la partida. Es solo lo que se ve: no cambia nada de la vida de nadie.
    /// </summary>
    public static class ClassActivityRules
    {
        /// <summary>Desde aquí alguien es de los que toman apuntes todos los meses.</summary>
        public const int Diligent = 60;

        /// <summary>Desde aquí alguien es de los que conversan en clases.</summary>
        public const int Outgoing = 60;

        /// <summary>
        /// Lo que hace el jugador y lo que hace cada persona de <paramref name="mates"/>, en ese orden (la más
        /// querida primero). Conversan a lo más dos parejas: tú con tu amistad, y las dos personas más sociables.
        /// </summary>
        public static (PlaceActivity Player, IReadOnlyList<PlaceActivity> Mates) For(World world, IReadOnlyList<Character> mates, bool testComing)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (mates == null)
            {
                throw new ArgumentNullException(nameof(mates));
            }

            Character player = world.Player;
            int month = (world.Date.Year * 12) + world.Date.Month;
            var doing = new PlaceActivity[mates.Count];
            for (int i = 0; i < mates.Count; i++)
            {
                bool writes = mates[i].Personality.Conscientiousness >= Diligent || (month + mates[i].Id) % 2 == 0;
                doing[i] = writes ? PlaceActivity.Write : PlaceActivity.Listen;
            }

            // Con una prueba encima nadie te conversa: estás en lo tuyo.
            PlaceActivity own = testComing || player.Personality.Conscientiousness >= Diligent ? PlaceActivity.Write : PlaceActivity.Listen;
            var free = Enumerable.Range(0, mates.Count).ToList();
            int friend = free.FindIndex(i => RelationshipRules.Feelings(world, player, mates[i]).Bond == RelationshipBond.Friend);
            if (friend >= 0 && !testComing && month % 2 == 0)
            {
                own = PlaceActivity.Talk;
                doing[friend] = PlaceActivity.Talk;
                free.Remove(friend);
            }

            // Quien es más aplicado de la sala tiene la mano levantada.
            if (free.Count > 0)
            {
                int first = free.OrderByDescending(i => mates[i].Personality.Conscientiousness).ThenBy(i => mates[i].Id).First();
                doing[first] = PlaceActivity.HandUp;
                free.Remove(first);
            }

            List<int> chatty = free.Where(i => mates[i].Personality.Extraversion >= Outgoing)
                .OrderByDescending(i => mates[i].Personality.Extraversion).ThenBy(i => mates[i].Id).Take(2).ToList();
            if (chatty.Count == 2)
            {
                doing[chatty[0]] = PlaceActivity.Talk;
                doing[chatty[1]] = PlaceActivity.Talk;
            }

            return (own, doing);
        }
    }
}
