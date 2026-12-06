using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Los sellos de una vida (D15-5f, idea 16): lo que logró de verdad al cerrarse su expediente.
    /// Lo usan el expediente cerrado (LifePresenter.ClosedFile) y el simulador, que cuenta cuántas
    /// vidas logran cada sello (D15-6f, idea 30): así los dos miden exactamente lo mismo.
    /// </summary>
    public static class SealRules
    {
        /// <summary>Los sellos que puede tener una vida, en orden.</summary>
        public static readonly string[] SealIds = { "pareja", "hijos", "nietos", "titulo", "casa", "sin_deudas", "jubilo", "ochenta" };

        /// <summary>La edad del sello "llegó a los 80" (la esperanza de vida al nacer en Chile es de unos 81 años, INE).</summary>
        public const int LongLifeAge = 80;

        /// <summary>
        /// Marca que queda en quien muere debiendo: al morir, sus deudas pasan a la herencia y
        /// desaparecen de su lista, pero no las pagó (ver InheritanceSettlement).
        /// </summary>
        public const string DiedInDebtFlag = "murio_con_deudas";

        /// <summary>
        /// Si tuvo pareja alguna vez en la vida: la tiene hoy, enviudó o le quedó un ex
        /// (al separarse quedan como ex, ver FamilyFactory.EndPartnership). Antes solo miraba
        /// la pareja del final, y quien se separó y no volvió a emparejarse perdía el sello.
        /// </summary>
        public static bool HadPartner(Character player) =>
            player.PartnerId.HasValue
            || player.LatePartnerId.HasValue
            || player.Relationships.Any(r => r.Bond == RelationshipBond.Ex);

        /// <summary>Qué sellos logró el jugador: al morir, o hasta hoy si sigue vivo.</summary>
        public static Dictionary<string, bool> Achieved(World world)
        {
            Character player = world.Player;
            GameDate end = player.DeathDate ?? world.Date;
            List<Character> children = world.ChildrenOf(player.Id).ToList();
            return new Dictionary<string, bool>
            {
                ["pareja"] = HadPartner(player),
                ["hijos"] = children.Count > 0,
                ["nietos"] = children.Any(c => world.ChildrenOf(c.Id).Count > 0),
                ["titulo"] = player.Degrees.Count > 0,
                ["casa"] = player.Home != null,
                ["sin_deudas"] = player.Debts.All(d => d.Balance <= 0) && !player.HasFlag(DiedInDebtFlag),
                ["jubilo"] = (player.Pension ?? 0) > 0 || player.ReceivesUniversalPension,
                ["ochenta"] = player.AgeInYears(end) >= LongLifeAge,
            };
        }
    }
}
