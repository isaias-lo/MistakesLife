using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La casa heredada en comunidad (herencia F2c-3, boceto B aprobado por Isaias el 06-12-2026). Con varios
    /// herederos la casa es de todos: venderla necesita el acuerdo de todos o un juicio de partición (Código Civil
    /// de Chile art. 1317; CCyC de Argentina art. 2365). En la notaría (o escribanía) decides con quien quiere
    /// venderla:
    /// - "conservar": pides que no se venda. Tu parte sigue siendo casa, no plata, y la familia sigue viviendo ahí.
    /// - "vender": aceptan vender y repartir. Tu parte pasa a tu cuenta.
    /// - "vender_parte": le vendes tu parte a quien quería quedársela o venderla, por lo que vale.
    /// Ningún valor se inventa: la casa vale lo que dijo la herencia (<see cref="InheritanceSettlement.HomeShare"/>).
    /// </summary>
    public static class InheritedHomeRules
    {
        /// <summary>Marca del jugador mientras tiene una casa heredada por decidir.</summary>
        public const string PendingFlag = "herencia.casa_por_decidir";

        public const string Keep = "conservar";
        public const string Sell = "vender";
        public const string SellShare = "vender_parte";

        /// <summary>Las decisiones que existen.</summary>
        public static readonly string[] Choices = { Keep, Sell, SellShare };

        /// <summary>La línea del diario de cada decisión.</summary>
        public static string JournalOf(string choice) => "diario.herencia.casa." + choice;

        /// <summary>La herencia con la casa por decidir (la más nueva), o null.</summary>
        public static InheritanceRecord? Pending(Character player) =>
            player.HasFlag(PendingFlag) ? player.Inheritances.LastOrDefault(r => r.HomeShare > 0 && r.HomeChoice.Length == 0) : null;

        /// <summary>
        /// Los otros herederos vivos y adultos de la casa por decidir, de quien recibió más a quien recibió menos: el
        /// primero es quien se sienta contigo en la notaría.
        /// </summary>
        public static IReadOnlyList<Character> CoHeirs(World world, Character player)
        {
            InheritanceRecord? record = Pending(player);
            if (record == null)
            {
                return Array.Empty<Character>();
            }

            return record.Shares.Where(s => s.Key != player.Id).OrderByDescending(s => s.Value).ThenBy(s => s.Key)
                .Select(s => world.TryGetCharacter(s.Key, out Character? c) ? c : null)
                .Where(c => c != null && c.IsAlive && c.AgeInYears(world.Date) >= InheritanceSettlement.AdultAge)
                .Select(c => c!).ToList();
        }

        /// <summary>
        /// Decide qué pasa con la casa. Vender o vender tu parte te paga tu parte en pesos de hoy; conservarla la deja
        /// como casa. Devuelve false si no había casa por decidir o la decisión no existe.
        /// </summary>
        public static bool Decide(World world, Character player, string choice)
        {
            InheritanceRecord? record = Pending(player);
            if (record == null || Array.IndexOf(Choices, choice) < 0)
            {
                return false;
            }

            record.HomeChoice = choice;
            player.ClearFlag(PendingFlag);
            if (choice != Keep)
            {
                double index = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
                decimal money = PayrollCalculator.ToToday(player.InheritedHomeShare, index);
                player.InheritedHomeShare = 0;
                player.Move(world.Date, "movimiento.herencia", money);
            }

            world.WriteJournal(player.Id, JournalOf(choice));
            return true;
        }
    }
}
