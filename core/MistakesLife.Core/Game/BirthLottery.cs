using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;

namespace MistakesLife.Core.Game
{
    /// <summary>
    /// "Al azar" de la ficha de Nueva vida (P4b): el país sale entre los que tienen
    /// <see cref="CountryDefinition.PlayerLottery"/>, todos con la misma probabilidad (decisión de
    /// Isaias del 06-12-2026: Chile y Argentina mitad y mitad). La ciudad, la comuna y la familia las
    /// elige después <see cref="Worlds.WorldFactory"/> con sus datos reales.
    /// </summary>
    public static class BirthLottery
    {
        /// <summary>
        /// El país donde nace la partida <paramref name="seed"/>, o null si ningún país entra en Al
        /// azar (entonces decide el peso de nacimiento de cada país).
        /// </summary>
        public static string? PickCountry(ContentDatabase content, ulong seed)
        {
            List<CountryDefinition> countries = content.Countries.Where(c => c.PlayerLottery).OrderBy(c => c.Id, System.StringComparer.Ordinal).ToList();
            if (countries.Count == 0)
            {
                return null;
            }

            GameRandom random = new GameRandom(seed).Fork("nueva_vida.pais");
            return countries[random.NextInt(countries.Count)].Id;
        }

        /// <summary>Una partida nueva de Al azar: el país mitad y mitad, el resto con datos reales.</summary>
        public static LifeSession NewLife(ContentDatabase content, ulong seed) =>
            new LifeSession(content, seed, PickCountry(content, seed));
    }
}
