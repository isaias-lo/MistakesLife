using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Pedir el crédito de la casa entre los dos (D7b-1d-4, pedido de Isaias del 04-12-2026: "el
    /// realismo, pero también pequeños retos"). Tu pareja, si viven juntos y tiene un ingreso, puede
    /// firmar contigo como codeudora o cotitular, pero:
    /// <list type="bullet">
    /// <item>tiene que aceptar: le preguntas y te contesta por Mensajito según cuánto te quiere y
    /// cuánto confía en ti; si dice que no, esperas unas semanas para volver a preguntar;</item>
    /// <item>el banco la revisa como a ti: deudas atrasadas, trabajo con contrato, meses en su trabajo;</item>
    /// <item>en Chile, sin matrimonio ni unión civil el banco pide más sueldo (codeudor no relacionado).</item>
    /// </list>
    /// Las reglas de cada país salen de <c>economia.vivienda.comprar.suma_pareja</c>.
    /// </summary>
    public static class PartnerLoanRules
    {
        /// <summary>La línea del diario cuando tu pareja acepta firmar contigo (te escribe por Mensajito).</summary>
        public const string AgreedJournal = "diario.casa.suma_pareja";

        /// <summary>La línea del diario cuando tu pareja no quiere firmar todavía (te escribe por Mensajito).</summary>
        public const string RefusedJournal = "diario.casa.pareja_no";

        /// <summary>Lo que el banco revisa de tu pareja, en orden.</summary>
        public static readonly string[] Checks = { "deudas", "contrato", "antiguedad", "renta" };

        /// <summary>Las reglas del país para sumar a la pareja, o null si allá no se puede.</summary>
        public static PartnerLoanDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Partner;

        /// <summary>
        /// La pareja con la que podría pedir el crédito entre los dos: el país lo permite, viven
        /// juntos y ella o él tiene un ingreso. Null si no se puede.
        /// </summary>
        public static Character? Partner(World world, ContentDatabase content, Character player)
        {
            if (Definition(content, player) == null || !CoupleRules.LivesWithPartner(world, player))
            {
                return null;
            }

            Character partner = world.GetCharacter(player.PartnerId!.Value);
            return RoommateRules.Income(world, content, partner) > 0 ? partner : null;
        }

        /// <summary>Si están casados o con unión civil (ante la ley) con esa persona.</summary>
        public static bool HasUnion(Character player, Character partner) =>
            player.UnionTypeId != null && player.SpouseId == partner.Id;

        /// <summary>Lo que suma el sueldo de su pareja al crédito: 0 si no firma con él o ya no se puede.</summary>
        public static decimal PartnerIncome(World world, ContentDatabase content, Character player) =>
            player.HomePurchase?.WithPartner == true && Partner(world, content, player) is Character partner
                ? RoommateRules.Income(world, content, partner)
                : 0;

        /// <summary>Si le preguntó y todavía no le contesta.</summary>
        public static bool Waiting(Character player) =>
            player.HomePurchase?.PartnerAnswerDate != null && player.HomePurchase.PartnerAgreed == null;

        /// <summary>Desde cuándo puede volver a preguntarle si le dijo que no (null si no le dijo que no).</summary>
        public static GameDate? NextAsk(ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            PartnerLoanDefinition? definition = Definition(content, player);
            return purchase?.PartnerAgreed == false && purchase.PartnerAnswerDate is GameDate answered && definition != null
                ? answered.AddWeeks(definition.RetryWeeks)
                : (GameDate?)null;
        }

        /// <summary>Si ahora puede preguntarle a su pareja si firma con él.</summary>
        public static bool CanAsk(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (!MortgageRules.CanDecide(player) || purchase!.Requests.Any(r => r.Result == null)
                || Partner(world, content, player) == null || purchase.PartnerAgreed == true || Waiting(player))
            {
                return false;
            }

            return !(NextAsk(content, player) is GameDate next) || world.Date.TotalWeeks >= next.TotalWeeks;
        }

        /// <summary>Le pregunta a su pareja si firma el crédito con él: contesta en unas semanas por Mensajito.</summary>
        public static void Ask(World world, ContentDatabase content, Character player)
        {
            if (!CanAsk(world, content, player))
            {
                throw new InvalidOperationException("Ahora no puede preguntarle a su pareja (no tiene, ya le preguntó o hay bancos revisando).");
            }

            player.HomePurchase!.PartnerAnswerDate = world.Date.AddWeeks(Math.Max(1, Definition(content, player)!.AnswerWeeks));
            player.HomePurchase.PartnerAgreed = null;
        }

        /// <summary>Si su pareja firmaría: te quiere y confía en ti lo que pide el país.</summary>
        public static bool Agrees(World world, ContentDatabase content, Character player, Character partner)
        {
            PartnerLoanDefinition definition = Definition(content, player)!;
            Relationship feelings = RelationshipRules.Feelings(world, partner, player);
            return feelings.Affection >= definition.MinAffection && feelings.Trust >= definition.MinTrust;
        }

        /// <summary>
        /// La semana en que contesta su pareja: si acepta, firma con él (el banco suma su sueldo); se
        /// anota en el diario y le escribe por Mensajito. Devuelve si contestó esta semana.
        /// </summary>
        public static bool Answer(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (purchase == null || !Waiting(player) || purchase.PartnerAnswerDate!.Value.TotalWeeks > world.Date.TotalWeeks)
            {
                return false;
            }

            Character? partner = Partner(world, content, player);
            bool agreed = partner != null && Agrees(world, content, player, partner);
            purchase.PartnerAgreed = agreed;
            purchase.WithPartner = agreed;
            if (partner != null)
            {
                world.WriteJournal(player.Id, agreed ? AgreedJournal : RefusedJournal);
            }

            return true;
        }

        /// <summary>
        /// Suma (o deja de sumar) a su pareja, que ya aceptó firmar. No se puede cambiar mientras hay
        /// bancos revisando: lo que revisan es lo que se pidió.
        /// </summary>
        public static void SetWithPartner(World world, ContentDatabase content, Character player, bool withPartner)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (!MortgageRules.CanDecide(player) || purchase!.Requests.Any(r => r.Result == null))
            {
                throw new InvalidOperationException("Primero tiene que elegir una casa, y no puede cambiarlo mientras los bancos revisan.");
            }

            if (withPartner && (purchase.PartnerAgreed != true || Partner(world, content, player) == null))
            {
                throw new InvalidOperationException("Su pareja no ha aceptado firmar con él.");
            }

            purchase.WithPartner = withPartner;
        }

        /// <summary>
        /// Lo que el banco revisa de su pareja, cada cosa con si cumple: no tener deudas atrasadas,
        /// trabajo con contrato, sus meses en el trabajo y, donde el país lo pide, los sueldos mínimos.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, bool>> Review(World world, ContentDatabase content, Character player)
        {
            var review = new List<KeyValuePair<string, bool>>();
            Character? partner = Partner(world, content, player);
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(content, player);
            if (partner == null || terms?.Partner == null)
            {
                return review;
            }

            review.Add(new KeyValuePair<string, bool>("deudas", !partner.Delinquent && !partner.Debts.Any(d => d.MonthsLate > 0)));
            // Una pareja que trabaja en algo que el juego no sigue (sin pega del juego) cuenta con contrato y con antigüedad.
            review.Add(new KeyValuePair<string, bool>("contrato", partner.Job == null || partner.Job.Kind != JobKind.Informal));
            review.Add(new KeyValuePair<string, bool>("antiguedad", partner.Job == null || partner.Job.MonthsInJob >= terms.MonthsInJob));
            if (MinimumIncome(world, content, player, partner) != null || OwnMinimumWithoutUnion(world, content, player, partner) != null)
            {
                review.Add(new KeyValuePair<string, bool>("renta", IncomeMet(world, content, player, partner)));
            }

            return review;
        }

        /// <summary>El primer problema que el banco ve en su pareja ("deudas", "contrato"...), o null si cumple todo.</summary>
        public static string? Problem(World world, ContentDatabase content, Character player)
        {
            IReadOnlyList<KeyValuePair<string, bool>> review = Review(world, content, player);
            if (review.Count == 0)
            {
                return "renta";
            }

            return review.Where(r => !r.Value).Select(r => r.Key).FirstOrDefault();
        }

        /// <summary>
        /// Lo que pide el banco de sueldo donde el país tiene mínimos (en pesos de hoy): con unión, lo
        /// mínimo de tu pareja; sin unión, lo mínimo de los dos juntos. Null si no hay mínimos.
        /// </summary>
        public static decimal? MinimumIncome(World world, ContentDatabase content, Character player, Character partner)
        {
            PartnerLoanDefinition definition = Definition(content, player)!;
            decimal unit = PurchaseRules.UnitValue(world, content, player);
            if (HasUnion(player, partner))
            {
                return definition.PartnerMinWithUnion > 0 ? Math.Round(definition.PartnerMinWithUnion * unit, MidpointRounding.AwayFromZero) : (decimal?)null;
            }

            return definition.JointMinWithoutUnion > 0 ? Math.Round(definition.JointMinWithoutUnion * unit, MidpointRounding.AwayFromZero) : (decimal?)null;
        }

        /// <summary>Sin unión, lo mínimo que tienes que ganar tú (en pesos de hoy), o null si no hay mínimo.</summary>
        public static decimal? OwnMinimumWithoutUnion(World world, ContentDatabase content, Character player, Character partner)
        {
            PartnerLoanDefinition definition = Definition(content, player)!;
            return !HasUnion(player, partner) && definition.OwnMinWithoutUnion > 0
                ? Math.Round(definition.OwnMinWithoutUnion * PurchaseRules.UnitValue(world, content, player), MidpointRounding.AwayFromZero)
                : (decimal?)null;
        }

        private static bool IncomeMet(World world, ContentDatabase content, Character player, Character partner)
        {
            decimal mine = ListingRules.NetIncome(player);
            decimal theirs = RoommateRules.Income(world, content, partner);
            decimal? needed = MinimumIncome(world, content, player, partner);
            if (HasUnion(player, partner))
            {
                return needed == null || theirs >= needed.Value;
            }

            decimal? own = OwnMinimumWithoutUnion(world, content, player, partner);
            return (needed == null || mine + theirs >= needed.Value) && (own == null || mine >= own.Value);
        }
    }
}
