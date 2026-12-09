using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El reajuste del arriendo de tu casa, con contraoferta (D7b-3b-2, idea 13 aprobada por Isaias el
    /// 08-12-2026): cuando toca reajustar con la inflación, la app te avisa de cuánto a cuánto sube. A veces
    /// tu arrendatario te escribe pidiendo dejarlo en la mitad (reajuste_pide_medio, estimación): cobras el
    /// reajuste completo (le duele) o cedes (lo agradece). El cambio rige desde el mes siguiente; si no
    /// respondes ese mes, queda el reajuste completo.
    /// </summary>
    public static class RentAdjustmentRules
    {
        /// <summary>Se reajustó el arriendo (llega el correo de la app).</summary>
        public const string AdjustJournal = "diario.casa.reajuste";

        /// <summary>Se reajustó y tu arrendatario te pidió dejarlo en la mitad (correo de la app y su Mensajito).</summary>
        public const string AskJournal = "diario.casa.reajuste_pide";

        public static readonly string[] Journals = { AdjustJournal, AskJournal };

        /// <summary>
        /// Recién se reajustó el arriendo (lo llama <see cref="HomeRentalRules.CollectMonth"/>): se anota y
        /// sale de la semilla si tu arrendatario pide dejarlo en la mitad.
        /// </summary>
        public static void Adjusted(World world, ContentDatabase content, Character player, double from)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental?.TenantId == null || rental.AdjustedPriceIndex <= from)
            {
                return;
            }

            rental.AdjustFromIndex = from;
            double chance = HomeRentalRules.Definition(content, player)?.AdjustAskChance ?? 0;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("reajuste_arriendo." + rental.TenantId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "." + world.Date.TotalWeeks.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            bool asks = rental.Trouble == RentTroubleStage.None && random.Chance(chance);
            rental.AdjustAskIndex = asks ? (from + rental.AdjustedPriceIndex) / 2 : 0;
            world.WriteJournal(player.Id, asks ? AskJournal : AdjustJournal);
        }

        /// <summary>Si tu arrendatario te está pidiendo dejar el reajuste en la mitad.</summary>
        public static bool IsAsking(Character player) => player.Home?.Rental is HomeRental rental && rental.TenantId != null && rental.AdjustAskIndex > 0;

        /// <summary>Pasa el mes sin que respondas: queda el reajuste completo.</summary>
        public static void Expire(Character player)
        {
            if (player.Home?.Rental is HomeRental rental)
            {
                rental.AdjustAskIndex = 0;
            }
        }

        /// <summary>
        /// Le respondes: cedes (desde el mes siguiente paga la mitad del reajuste, y lo agradece) o le cobras
        /// el reajuste completo (le duele).
        /// </summary>
        public static bool Answer(World world, Character player, bool meetHalfway)
        {
            if (!IsAsking(player))
            {
                return false;
            }

            HomeRental rental = player.Home!.Rental!;
            if (meetHalfway)
            {
                rental.AdjustedPriceIndex = rental.AdjustAskIndex;
                RentTroubleRules.Feel(world, player, affection: 5, resentment: 0, trust: 5);
            }
            else
            {
                RentTroubleRules.Feel(world, player, affection: -3, resentment: 5, trust: 0);
            }

            rental.AdjustAskIndex = 0;
            return true;
        }
    }
}
