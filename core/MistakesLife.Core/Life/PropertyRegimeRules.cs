using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// El régimen de bienes de una pareja unida ante la ley (JD2a): de quién es la plata que juntan
    /// mientras dura la unión. Se elige al hacerlo oficial y pesa el día en que la unión termina.
    /// </summary>
    public static class PropertyRegimeRules
    {
        /// <summary>Sociedad conyugal: lo que ganan casados es de los dos. Es la regla en Chile si no eligen otra (no entre personas del mismo sexo, Ley 21.400).</summary>
        public const string Joint = "sociedad_conyugal";

        /// <summary>Separación de bienes: cada uno lo suyo. Es la regla del Acuerdo de Unión Civil si no eligen otra.</summary>
        public const string Separate = "separacion";

        /// <summary>Participación en los gananciales: cada uno administra lo suyo y al final se reparte lo que creció.</summary>
        public const string Gains = "gananciales";

        /// <summary>Comunidad de bienes del Acuerdo de Unión Civil (Ley 20.830, art. 15).</summary>
        public const string Community = "comunidad";

        public static readonly string[] All = { Joint, Separate, Gains, Community };

        /// <summary>El régimen que anotaron en el formulario, antes del día: "pareja.bienes.separacion".</summary>
        public const string ChosenFlagPrefix = "pareja.bienes.";

        /// <summary>El régimen que eligieron en el formulario; sin elección, cada uno lo suyo.</summary>
        public static string Chosen(Character player) =>
            Array.Find(All, r => player.HasFlag(ChosenFlagPrefix + r)) ?? Separate;

        /// <summary>Si al terminar hay que repartir lo que juntaron.</summary>
        public static bool Shares(string? regime) => regime != null && regime != Separate;

        /// <summary>Empieza el régimen: se anota la plata que tenía ese día, en dinero del inicio, para repartir solo lo que venga.</summary>
        public static void Start(World world, Character player, string regime)
        {
            if (Array.IndexOf(All, regime) < 0)
            {
                throw new ArgumentException($"El régimen de bienes '{regime}' no existe.", nameof(regime));
            }

            player.PropertyRegime = regime;
            player.MoneyAtUnion = player.Money / PriceIndex(world, player);
        }

        /// <summary>
        /// Lo que el jugador le pagaría a su cónyuge si repartieran hoy (negativo si lo recibe), a precios de
        /// hoy: la mitad de la diferencia entre lo que juntó cada uno durante la unión. El juego solo lleva la
        /// cuenta del jugador, así que lo del cónyuge se estima por su sueldo comparado con el del jugador.
        /// </summary>
        public static decimal Balance(World world, Character player, Character spouse)
        {
            if (!Shares(player.PropertyRegime))
            {
                return 0;
            }

            decimal saved = Math.Max(0, player.Money - player.MoneyAtUnion * PriceIndex(world, player));
            decimal mine = player.Job?.Salary ?? 0;
            decimal theirs = spouse.Job?.Salary ?? 0;
            // Lo que juntó cada uno se mide contra el que más gana, para que nadie reciba más que lo que el otro juntó.
            decimal ratio = mine > 0 ? Math.Min(2, theirs / mine) : theirs > 0 ? 2 : 0;
            return Math.Round(saved * (1 - ratio) / 2, 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Reparte lo que juntaron (al divorciarse o terminar la unión civil) y cierra el régimen. Devuelve lo que pagó (negativo si recibió).</summary>
        public static decimal Settle(World world, Character player, Character spouse)
        {
            decimal balance = Balance(world, player, spouse);
            Clear(player);
            if (balance != 0)
            {
                player.Move(world.Date, SettlementMovement, -balance);
            }

            return balance;
        }

        public const string SettlementMovement = "movimiento.reparto_bienes";

        /// <summary>Ya no hay régimen (terminó la unión).</summary>
        public static void Clear(Character player)
        {
            player.PropertyRegime = null;
            player.MoneyAtUnion = 0;
        }

        private static decimal PriceIndex(World world, Character player) =>
            player.Residence == null ? 1 : (decimal)(world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1);
    }
}
