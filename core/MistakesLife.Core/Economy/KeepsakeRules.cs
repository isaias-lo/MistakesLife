using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El recuerdo de la familia (herencia, idea 13 aprobada por Isaias el 06-12-2026): cuando muere alguien mayor
    /// de la familia, sus cosas de la casa se quedan con el hijo o nieto que más quería. Ese objeto aparece en tu
    /// pieza en 3D y la ficha "Lo que heredaste" dice de quién era. Los muebles y objetos de la casa son parte de
    /// la herencia como cualquier bien (Código Civil de Chile art. 951; CCyC de Argentina art. 2277); qué objeto
    /// es sale siempre igual de la partida y de quien murió.
    /// </summary>
    public static class KeepsakeRules
    {
        /// <summary>Desde qué edad alguien deja un objeto de los de antes (el reloj de pared, la máquina de coser, la radio).</summary>
        public const int MinAge = 50;

        /// <summary>Los recuerdos que existen, cada uno con su modelo en la pieza.</summary>
        public static readonly string[] All = { "reloj", "maquina_coser", "radio" };

        /// <summary>
        /// El recuerdo que le toca a <paramref name="heir"/> de <paramref name="deceased"/>: vacío si no es quien más
        /// quería o si murió joven.
        /// </summary>
        public static string For(World world, Character deceased, Character heir, Character? favorite)
        {
            if (favorite == null || favorite.Id != heir.Id)
            {
                return string.Empty;
            }

            int age = deceased.DeathDate is Time.GameDate died ? deceased.AgeInYears(died) : deceased.AgeInYears(world.Date);
            if (age < MinAge)
            {
                return string.Empty;
            }

            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("herencia.recuerdo." + deceased.Id));
            return All[random.NextInt(All.Length)];
        }

        /// <summary>El recuerdo más nuevo que tiene el jugador, o null si no tiene ninguno.</summary>
        public static InheritanceRecord? Latest(Character player) =>
            player.Inheritances.LastOrDefault(r => r.Keepsake.Length > 0);
    }
}
