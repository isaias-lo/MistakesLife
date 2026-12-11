using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Copiaron tu aviso (D7b-3b-2, idea 10 aprobada por Isaias el 08-12-2026): mientras tu casa está
    /// publicada, alguien puede usar tus fotos a un precio que tienta y cobrar la garantía antes de
    /// mostrar la casa (la PDI alerta cada verano; aviso_copiado es una estimación). Mi Techo o Mudate te
    /// muestran los avisos parecidos al tuyo: si ves el falso y avisas a la app, lo bajan y nadie cae. Si
    /// no, cuando te escriben tus postulantes también te escribe quien cayó, que pagó la garantía y espera
    /// las llaves. Tú no pierdes plata, pero queda el gancho "Poner la denuncia", que solo guarda la marca
    /// para el futuro módulo de Justicia (pedido de Isaias del 06-12-2026).
    /// </summary>
    public static class CopiedListingRules
    {
        /// <summary>Te escribió quien cayó con el aviso falso (le llega un Mensajito suyo y el correo de la app).</summary>
        public const string CopiedJournal = "diario.casa.aviso_copiado";

        /// <summary>La app bajó el aviso falso que reportaste.</summary>
        public const string TakenDownJournal = "diario.casa.aviso_falso_bajado";

        public static readonly string[] Journals = { CopiedJournal, TakenDownJournal };

        /// <summary>La marca de la denuncia (la lee el módulo de Justicia).</summary>
        public const string ReportKind = "denuncia.aviso_copiado";

        /// <summary>Quien manda el Mensajito: la persona que cayó con el aviso falso.</summary>
        public const string VictimSender = "victima_aviso";

        /// <summary>
        /// Al publicar: sale de la semilla si alguien copia tu aviso y a qué precio (precio_copiado de lo
        /// que pides).
        /// </summary>
        public static void Roll(World world, ContentDatabase content, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            HomeRentalDefinition? definition = HomeRentalRules.Definition(content, player);
            if (rental?.ListedWeek == null || definition == null || definition.CopiedChance <= 0)
            {
                return;
            }

            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("aviso_copiado." + player.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "." + rental.ListedWeek.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            rental.CopiedRent = random.Chance(definition.CopiedChance) ? HomeRentalRules.Rounded(rental.BaseRent * (decimal)definition.CopiedPrice) : 0;
        }

        /// <summary>Si hay un aviso falso con tus fotos que la app todavía no baja.</summary>
        public static bool IsUp(Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            return rental != null && rental.CopiedRent > 0 && !rental.CopyReported;
        }

        /// <summary>
        /// Llegan los postulantes (lo llama <see cref="HomeRentalRules.ReceiveApplicants"/>): si el aviso
        /// falso sigue arriba, alguien ya cayó y te escribe.
        /// </summary>
        public static void Fall(World world, ContentDatabase content, Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            if (rental == null || !IsUp(player) || rental.CopyVictimId != null)
            {
                return;
            }

            Character victim = FamilyFactory.CreateTenantApplicant(world, content, player, VictimIndex);
            rental.CopyVictimId = victim.Id;
            world.WriteJournal(player.Id, CopiedJournal);
        }

        /// <summary>Quien cayó con el aviso falso, o null.</summary>
        public static Character? Victim(World world, Character player)
        {
            int? id = player.Home?.Rental?.CopyVictimId;
            return id is int victim && world.TryGetCharacter(victim, out Character? person) ? person : null;
        }

        /// <summary>Avisas a la app: bajan el aviso falso.</summary>
        public static bool TakeDown(World world, Character player)
        {
            if (!IsUp(player))
            {
                return false;
            }

            player.Home!.Rental!.CopyReported = true;
            world.WriteJournal(player.Id, TakenDownJournal);
            return true;
        }

        /// <summary>Si todavía puede decidir poner la denuncia: alguien cayó y no la ha puesto.</summary>
        public static bool CanReport(Character player)
        {
            HomeRental? rental = player.Home?.Rental;
            return rental?.CopyVictimId != null && !rental.CopyFiled;
        }

        /// <summary>Pone la denuncia: solo guarda la marca para el módulo de Justicia.</summary>
        public static bool Report(World world, Character player)
        {
            if (!CanReport(player))
            {
                return false;
            }

            player.Home!.Rental!.CopyFiled = true;
            Night.NightRules.Report(world, player, ReportKind, true);
            return true;
        }

        /// <summary>El número de la persona que crea la fábrica para quien cayó (los postulantes usan 0, 1, 2...).</summary>
        private const int VictimIndex = 90;
    }
}
