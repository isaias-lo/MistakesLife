using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Tu testamento (herencia, idea 18, con las ideas 23 y 26; bocetos aprobados por Isaias el 12-12-2026):
    /// - La ley decide la mayor parte: la libre disposición (Chile: la cuarta libre, Código Civil art. 1184; Argentina:
    ///   un tercio con hijos, CCyC art. 2445) puede ir a quien quieras, también fuera de la familia o a una fundación
    ///   (idea 23); la cuarta de mejoras (solo Chile) solo a un hijo, un nieto o tu pareja (art. 1195).
    /// - Antes de firmar ves cuánto recibiría cada uno con tu plata de hoy (idea 26, <see cref="Preview"/>).
    /// - Se firma ante notario y tres testigos (Chile, art. 1014) o escribano (Argentina, CCyC art. 2479), con su
    ///   costo; en Argentina también de puño y letra, gratis (CCyC art. 2477).
    /// - Al morir, lo reparte <see cref="InheritanceSettlement"/>. Si quien elegiste murió antes, esa parte vuelve a
    ///   repartirse como dice la ley. Sin herederos por ley, todo puede ir a quien elegiste.
    /// El juego lo ofrece desde los 18 años.
    /// </summary>
    public static class WillRules
    {
        /// <summary>Desde qué edad puedes hacer tu testamento en el juego.</summary>
        public const int MinAge = 18;

        /// <summary>El movimiento de la cuenta cuando pagas la notaría o el escribano.</summary>
        public const string PaymentMove = "movimiento.testamento";

        /// <summary>La línea del diario cuando firmas tu testamento.</summary>
        public const string SignedJournal = "diario.testamento.firmado";

        /// <summary>La clave del nombre de una forma de firmarlo ("testamento.forma.notaria").</summary>
        public static string FormKey(string form) => "testamento.forma." + form;

        /// <summary>Las razones que pueden quedar escritas junto al nombre (lo que lee tu familia).</summary>
        public static readonly string[] Reasons = { "acompano", "quiero", "amistad", "ayudar" };

        /// <summary>Desde este cariño menos rencor, la razón que queda escrita es "que me acompañó".</summary>
        public const int CloseLiking = 50;

        /// <summary>Cómo se hace un testamento en el país donde vive, o null si el país no lo tiene.</summary>
        public static WillDefinition? Rules(ContentDatabase content, Character player) =>
            player.Residence == null ? null : content.GetCountry(player.Residence.CountryId).Economy?.Inheritance?.Will;

        /// <summary>Si puede hacer su testamento: tiene la edad, su país lo tiene y todavía no lo firma ni va a firmarlo.</summary>
        public static bool CanStart(World world, ContentDatabase content, Character player) =>
            player.IsAlive && player.AgeInYears(world.Date) >= MinAge && Rules(content, player)?.Forms.Count > 0
            && player.Will == null && player.WillDraft == null;

        /// <summary>
        /// Lo que dejarías si murieras hoy, en pesos de hoy: tu dinero y lo ahorrado, lo de tu pensión, tu parte de la
        /// casa, menos las deudas que no se borran al morir. Lo mismo que reparte <see cref="InheritanceSettlement"/>,
        /// sin tocar nada.
        /// </summary>
        public static decimal EstateToday(World world, ContentDatabase content, Character player)
        {
            if (player.Residence == null)
            {
                return 0;
            }

            EconomyDefinition? rules = content.GetCountry(player.Residence.CountryId).Economy;
            double index = world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            decimal cash = player.Money + (player.Account?.Goals.Sum(g => g.Balance) ?? 0);
            decimal fund = PayrollCalculator.ToToday(player.PensionFund, index);
            decimal home = rules?.Inheritance == null ? 0 : InheritanceSettlement.HomeShare(world, content, player, rules.Inheritance)
                + PayrollCalculator.ToToday(player.InheritedHomeShare, index);
            decimal debts = player.Debts.Where(d => !(rules?.Debts?.Type(d.TypeId)?.EndsAtDeath ?? false)).Sum(d => d.Balance);
            return cash + fund + home - debts;
        }

        /// <summary>
        /// A quiénes les puedes dejar tu libre disposición: primero quienes heredan por ley, después tu pareja si no
        /// viven juntos, tus amistades (de la más cercana a la menos) y al final las fundaciones del país.
        /// </summary>
        public static IReadOnlyList<WillCandidate> Candidates(World world, ContentDatabase content, Character player)
        {
            var list = new List<WillCandidate>();
            InheritanceDefinition? inheritance = player.Residence == null ? null : content.GetCountry(player.Residence.CountryId).Economy?.Inheritance;
            if (inheritance == null)
            {
                return list;
            }

            var seen = new HashSet<int>();
            foreach (KeyValuePair<Character, double> heir in InheritanceSettlement.Heirs(world, player, inheritance))
            {
                seen.Add(heir.Key.Id);
                list.Add(new WillCandidate(heir.Key.Id, string.Empty, true, CanReceiveBetterment(world, player, heir.Key, inheritance)));
            }

            if (player.PartnerId.HasValue && world.TryGetCharacter(player.PartnerId.Value, out Character? partner) && partner.IsAlive && seen.Add(partner.Id))
            {
                list.Add(new WillCandidate(partner.Id, string.Empty, false, false));
            }

            foreach (Character friend in Life.RelationshipRules.WithBond(world, player, RelationshipBond.Friend)
                .Where(f => f.IsAlive && f.AgeInYears(world.Date) >= MinAge)
                .OrderByDescending(f => InheritanceSettlement.Liking(world, player, f)).ThenBy(f => f.Id))
            {
                if (seen.Add(friend.Id))
                {
                    list.Add(new WillCandidate(friend.Id, string.Empty, false, false));
                }
            }

            foreach (string foundation in inheritance.Will?.Foundations ?? new List<string>())
            {
                list.Add(new WillCandidate(null, foundation, false, false));
            }

            return list;
        }

        /// <summary>
        /// Si esa persona puede recibir la cuarta de mejoras: el país la tiene, hereda por ley y es tu hija, hijo, nieta,
        /// nieto o tu pareja.
        /// </summary>
        public static bool CanReceiveBetterment(World world, Character player, Character person, InheritanceDefinition inheritance) =>
            inheritance.Betterment > 0 && person.IsAlive
            && (InheritanceSettlement.IsDescendant(world, player, person) || person.Id == player.PartnerId)
            && InheritanceSettlement.Heirs(world, player, inheritance).Any(h => h.Key.Id == person.Id);

        /// <summary>
        /// Reparte lo que queda (los bienes menos las deudas) entre los herederos por ley y lo que eligió el testamento.
        /// Sin testamento, todo como dice la ley. Si quien eligió el testamento murió o ya no puede recibir, esa parte
        /// vuelve a la ley. Sin herederos por ley, la libre disposición se lleva todo.
        /// </summary>
        public static WillDistribution Distribute(World world, Character deceased, InheritanceDefinition inheritance,
            decimal estate, IReadOnlyList<KeyValuePair<Character, double>> heirs, Will? will)
        {
            var result = new WillDistribution();
            double total = heirs.Sum(h => h.Value);
            Character? freeTo = will?.FreeToId is int freeId && world.TryGetCharacter(freeId, out Character? f) && f.IsAlive ? f : null;
            string foundation = freeTo == null && will != null && (inheritance.Will?.Foundations.Contains(will.FreeToFoundation) ?? false)
                ? will.FreeToFoundation : string.Empty;
            Character? betterTo = will?.BettermentToId is int betterId && world.TryGetCharacter(betterId, out Character? b)
                && heirs.Any(h => h.Key.Id == betterId)
                && (InheritanceSettlement.IsDescendant(world, deceased, b) || b.Id == deceased.PartnerId) ? b : null;
            bool gives = estate > 0 && (freeTo != null || foundation.Length > 0);
            decimal free = !gives ? 0 : total <= 0 ? estate : Math.Round(estate * (decimal)inheritance.FreePortion, MidpointRounding.AwayFromZero);
            decimal better = estate > 0 && total > 0 && betterTo != null && inheritance.Betterment > 0
                ? Math.Round(estate * (decimal)inheritance.Betterment, MidpointRounding.AwayFromZero) : 0;
            decimal byLaw = estate - free - better;
            if (total > 0)
            {
                foreach (KeyValuePair<Character, double> heir in heirs)
                {
                    result.People[heir.Key.Id] = Math.Round(byLaw * (decimal)(heir.Value / total), MidpointRounding.AwayFromZero);
                }
            }

            if (betterTo != null)
            {
                result.People[betterTo.Id] = result.Of(betterTo.Id) + better;
            }

            if (freeTo != null)
            {
                result.People[freeTo.Id] = result.Of(freeTo.Id) + free;
            }
            else if (foundation.Length > 0)
            {
                result.Foundation = foundation;
                result.ToFoundation = free;
            }

            return result;
        }

        /// <summary>
        /// Cuánto recibiría cada uno si murieras hoy (idea 26), en pesos de hoy: con un testamento que deja la libre
        /// disposición a esa persona o fundación (y las mejoras a esa otra), o sin testamento si no eliges a nadie.
        /// </summary>
        public static WillDistribution Preview(World world, ContentDatabase content, Character player,
            int? freeToId, string foundation, int? bettermentToId)
        {
            InheritanceDefinition? inheritance = player.Residence == null ? null : content.GetCountry(player.Residence.CountryId).Economy?.Inheritance;
            if (inheritance == null)
            {
                return new WillDistribution();
            }

            Will? will = freeToId.HasValue || foundation.Length > 0 || bettermentToId.HasValue
                ? new Will(world.Date, string.Empty) { FreeToId = freeToId, FreeToFoundation = freeToId.HasValue ? string.Empty : foundation, BettermentToId = bettermentToId }
                : null;
            return Distribute(world, player, inheritance, EstateToday(world, content, player), InheritanceSettlement.Heirs(world, player, inheritance), will);
        }

        /// <summary>Lo que cuesta firmar de esa forma, en pesos de hoy (0 si es gratis o no existe).</summary>
        public static decimal CostToday(World world, ContentDatabase content, Character player, string form)
        {
            WillFormDefinition? definition = Rules(content, player)?.Form(form);
            if (definition == null || player.Residence == null)
            {
                return 0;
            }

            return PayrollCalculator.ToToday(definition.Cost, world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1);
        }

        /// <summary>
        /// Deja listo el testamento para firmarlo la semana que viene (en la notaría, la escribanía o en tu casa).
        /// Devuelve false si no puede (edad, país, ya tiene uno, elección que la ley no permite o no le alcanza la plata).
        /// </summary>
        public static bool Prepare(World world, ContentDatabase content, Character player, string form,
            int? freeToId, string foundation, int? bettermentToId)
        {
            if (!CanStart(world, content, player) || Rules(content, player)!.Form(form) == null)
            {
                return false;
            }

            IReadOnlyList<WillCandidate> candidates = Candidates(world, content, player);
            if (freeToId.HasValue && !candidates.Any(c => c.PersonId == freeToId))
            {
                return false;
            }

            if (!freeToId.HasValue && foundation.Length > 0 && !candidates.Any(c => c.Foundation == foundation))
            {
                return false;
            }

            if (bettermentToId.HasValue && !candidates.Any(c => c.PersonId == bettermentToId && c.CanBetterment))
            {
                return false;
            }

            if ((!freeToId.HasValue && foundation.Length == 0 && !bettermentToId.HasValue)
                || player.Money < CostToday(world, content, player, form))
            {
                return false;
            }

            player.WillDraft = new Will(world.Date.AddWeeks(1), form)
            {
                FreeToId = freeToId,
                FreeToFoundation = freeToId.HasValue ? string.Empty : foundation,
                BettermentToId = bettermentToId,
            };
            return true;
        }

        /// <summary>Si esta semana toca firmar el testamento que dejaste listo.</summary>
        public static bool IsDue(World world, Character player) =>
            player.WillDraft != null && player.WillDraft.Date.TotalWeeks <= world.Date.TotalWeeks;

        /// <summary>
        /// Firma el testamento que dejaste listo: paga la notaría o el escribano (de puño y letra es gratis) y queda
        /// guardado hasta que mueras. Devuelve false si no había nada por firmar.
        /// </summary>
        public static bool Sign(World world, ContentDatabase content, Character player)
        {
            Will? draft = player.WillDraft;
            if (draft == null)
            {
                return false;
            }

            decimal cost = CostToday(world, content, player, draft.Form);
            if (cost > 0)
            {
                player.Move(world.Date, PaymentMove, -cost);
            }

            draft.Date = world.Date;
            draft.Cost = cost;
            draft.AgeAtSigning = player.AgeInYears(world.Date);
            draft.Reason = ReasonFor(world, player, draft);
            player.Will = draft;
            player.WillDraft = null;
            world.WriteJournal(player.Id, SignedJournal);
            return true;
        }

        /// <summary>No firmas todavía: el borrador se descarta (puedes volver a hacerlo cuando quieras).</summary>
        public static bool Postpone(Character player)
        {
            if (player.WillDraft == null)
            {
                return false;
            }

            player.WillDraft = null;
            return true;
        }

        /// <summary>
        /// La razón que queda escrita, según quién recibe: a una fundación, "ayudar"; a una amistad, "amistad"; a
        /// alguien muy cercano, "acompano"; si no, "quiero".
        /// </summary>
        public static string ReasonFor(World world, Character player, Will will)
        {
            int? id = will.FreeToId ?? will.BettermentToId;
            if (id == null || !world.TryGetCharacter(id.Value, out Character? person))
            {
                return "ayudar";
            }

            if (Life.RelationshipRules.Feelings(world, player, person).Bond == RelationshipBond.Friend)
            {
                return "amistad";
            }

            return InheritanceSettlement.Liking(world, player, person) >= CloseLiking ? "acompano" : "quiero";
        }
    }
}
