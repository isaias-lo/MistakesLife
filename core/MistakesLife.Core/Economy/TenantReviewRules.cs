using MistakesLife.Core.Characters;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Tu referencia del arrendatario que se fue (D7b-3b-2, idea 8 aprobada por Isaias el 08-12-2026, como
    /// las reseñas de huéspedes): al terminar el arriendo (o el juicio) dices cómo pagaba. Queda guardada en
    /// esa persona: es lo que verá el próximo dueño en su carta de postulante. Puedes decir la verdad o no,
    /// como los dueños reales (referencia_miente); a quien sale mal parado le duele.
    /// </summary>
    public static class TenantReviewRules
    {
        /// <summary>Dejaste tu referencia (llega el correo de la app).</summary>
        public const string ReviewJournal = "diario.casa.resena";

        public static readonly string[] Journals = { ReviewJournal };

        /// <summary>Se fue tu arrendatario: queda pendiente tu referencia (lo llaman End y el lanzamiento).</summary>
        public static void TenantLeft(OwnedHome home, Character? tenant)
        {
            home.LastTenantId = tenant != null && tenant.IsAlive ? tenant.Id : (int?)null;
        }

        /// <summary>Quien te arrendó y todavía espera tu referencia, o null.</summary>
        public static Character? Pending(World world, Character player)
        {
            int? id = player.Home?.LastTenantId;
            return id is int last && world.TryGetCharacter(last, out Character? person) && person.IsAlive ? person : null;
        }

        /// <summary>Deja tu referencia de quien te arrendó.</summary>
        public static bool Review(World world, Character player, HomeRentalRules.Reference review)
        {
            Character? tenant = Pending(world, player);
            if (tenant == null)
            {
                return false;
            }

            tenant.LandlordReview = review.ToString();
            Relationship feelings = RelationshipRules.Edit(world, tenant, player);
            if (review == HomeRentalRules.Reference.Good)
            {
                feelings.Affection += 3;
            }
            else
            {
                feelings.Resentment += review == HomeRentalRules.Reference.Bad ? 10 : 3;
            }

            player.Home!.LastTenantId = null;
            world.WriteJournal(player.Id, ReviewJournal);
            return true;
        }

        /// <summary>Lo que dijo de esa persona quien le arrendó antes en el juego, o null si nadie dejó referencia.</summary>
        public static HomeRentalRules.Reference? Of(Character person) =>
            System.Enum.TryParse(person.LandlordReview, out HomeRentalRules.Reference review) && person.LandlordReview.Length > 0 ? review : (HomeRentalRules.Reference?)null;
    }
}
