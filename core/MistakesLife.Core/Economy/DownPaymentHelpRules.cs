using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cuando no te alcanza el pie de la casa que elegiste (D7b-1c2), las salidas de la vida real:
    /// pedirle ayuda a tu familia (te contesta por Mensajito en días, y da lo que puede según su vida
    /// y cuánto te quiere) o abrir una meta de ahorro por lo que te falta, con cuántos meses te toma.
    /// Lo que te dan llega a tu saldo como una ayuda, no como un sueldo. Lo que puede dar cada uno
    /// viene de "comprar.ayuda_pie" del país.
    /// </summary>
    public static class DownPaymentHelpRules
    {
        /// <summary>El movimiento de la cartola cuando tu familia te da plata para el pie.</summary>
        public const string GiftMovement = "movimiento.ayuda_pie";

        /// <summary>Lo que contesta: "si" (te dio algo) o "no".</summary>
        public static readonly string[] Results = { "si", "no" };

        /// <summary>Lo que el país dice de la ayuda de la familia, o null si no la tiene.</summary>
        public static DownPaymentHelpDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.DownPaymentHelp;

        /// <summary>La línea del diario cuando contesta: "diario.casa.ayuda_pie.madre.si".</summary>
        public static string Journal(string role, string result) => "diario.casa.ayuda_pie." + role + "." + result;

        /// <summary>Cuánto te falta hoy para el pie de la casa que elegiste, con ese pie y esos años (0 si te alcanza).</summary>
        public static decimal Shortfall(World world, ContentDatabase content, Character player, double downShare, int years)
        {
            if (!MortgageRules.CanDecide(player))
            {
                return 0;
            }

            PurchaseQuote quote = PurchaseRules.Quote(world, content, player, MortgageRules.ListingOf(player.HomePurchase!), downShare, years);
            return Math.Max(0, quote.DownPayment - PurchaseRules.Savings(player));
        }

        /// <summary>A quiénes de tu familia les puedes pedir (vivos), con lo que son tuyos ("madre", "padre").</summary>
        public static IReadOnlyList<KeyValuePair<string, Character>> Relatives(World world, ContentDatabase content, Character player)
        {
            var relatives = new List<KeyValuePair<string, Character>>();
            DownPaymentHelpDefinition? help = Definition(content, player);
            if (help == null)
            {
                return relatives;
            }

            foreach (string role in help.Roles)
            {
                foreach (Character person in ChatSystem.PeopleAs(world, player, role))
                {
                    if (person.IsAlive && relatives.All(r => r.Value.Id != person.Id))
                    {
                        relatives.Add(new KeyValuePair<string, Character>(role, person));
                    }
                }
            }

            return relatives;
        }

        /// <summary>Lo que ya le pediste a esa persona por esta casa, o null.</summary>
        public static FamilyHelpRequest? RequestTo(Character player, int personId) =>
            player.HomePurchase?.FamilyHelp.FirstOrDefault(h => h.PersonId == personId);

        /// <summary>Si le puedes pedir ayuda a esa persona: eligió casa, le falta pie y todavía no se lo pidió.</summary>
        public static bool CanAsk(World world, ContentDatabase content, Character player, int personId, decimal shortfall) =>
            MortgageRules.CanDecide(player)
            && shortfall > 0
            && RequestTo(player, personId) == null
            && Relatives(world, content, player).Any(r => r.Value.Id == personId);

        /// <summary>Le pide a esa persona lo que le falta para el pie. Contesta en las semanas del país.</summary>
        public static FamilyHelpRequest Ask(World world, ContentDatabase content, Character player, int personId, decimal shortfall)
        {
            if (!CanAsk(world, content, player, personId, shortfall))
            {
                throw new InvalidOperationException("No se le puede pedir ayuda para el pie a esa persona ahora.");
            }

            DownPaymentHelpDefinition help = Definition(content, player)!;
            string role = Relatives(world, content, player).First(r => r.Value.Id == personId).Key;
            var request = new FamilyHelpRequest(personId, role, world.Date.AddWeeks(Math.Max(1, help.AnswerWeeks)), Math.Round(shortfall, MidpointRounding.AwayFromZero));
            player.HomePurchase!.FamilyHelp.Add(request);
            return request;
        }

        /// <summary>
        /// Cuánto te daría hoy esa persona si le pides eso: nada si no te quiere lo suficiente o no
        /// tiene de dónde; si no, hasta sus sueldos del país (la mitad si te quiere, pero no tanto),
        /// sin pasarse de lo que pediste. En miles redondos.
        /// </summary>
        public static decimal Offer(World world, ContentDatabase content, Character player, Character person, decimal asked)
        {
            DownPaymentHelpDefinition? help = Definition(content, player);
            if (help == null || !person.IsAlive || asked <= 0)
            {
                return 0;
            }

            int affection = RelationshipRules.Feelings(world, person, player).Affection;
            if (affection < help.MinAffection)
            {
                return 0;
            }

            decimal capacity;
            if (person.WorkStatus == WorkStatus.Retired)
            {
                decimal median = person.Residence == null ? 0 : content.GetCountry(person.Residence.CountryId).Economy?.Housing?.Terms?.WorkerMedianIncome ?? 0;
                capacity = ListingRules.Today(world, person, median) * (decimal)help.RetiredSalaries;
            }
            else
            {
                capacity = RoommateRules.Income(world, content, person) * (decimal)help.WorkingSalaries;
            }

            if (affection < help.FullAffection)
            {
                capacity /= 2;
            }

            decimal amount = Math.Min(asked, capacity);
            return Math.Max(0, Math.Floor(amount / 1000m) * 1000m);
        }

        /// <summary>
        /// La semana en que contestan: cada uno da lo que puede (llega a tu saldo) y se anota en el
        /// diario, con lo que te escribe por Mensajito. Devuelve cuántos contestaron.
        /// </summary>
        public static int Answer(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (purchase == null)
            {
                return 0;
            }

            int answered = 0;
            foreach (FamilyHelpRequest request in purchase.FamilyHelp.Where(h => h.Amount == null && h.AnswerDate.TotalWeeks <= world.Date.TotalWeeks))
            {
                decimal amount = world.TryGetCharacter(request.PersonId, out Character? person) && person != null
                    ? Offer(world, content, player, person, request.Asked)
                    : 0;
                request.Amount = amount;
                if (amount > 0)
                {
                    player.Move(world.Date, GiftMovement, amount, request.Role);
                }

                world.WriteJournal(player.Id, Journal(request.Role, amount > 0 ? "si" : "no"));
                answered++;
            }

            return answered;
        }

        /// <summary>Cuánto te ha dado tu familia para el pie de esta casa.</summary>
        public static decimal Given(Character player) => player.HomePurchase?.FamilyHelp.Sum(h => h.Amount ?? 0) ?? 0;

        /// <summary>Tu meta de ahorro para el pie, si ya la abriste.</summary>
        public static SavingsGoal? Goal(ContentDatabase content, Character player)
        {
            string? kind = Definition(content, player)?.Goal;
            return kind == null ? null : player.Account?.Goals.FirstOrDefault(g => g.KindId == kind);
        }

        /// <summary>Si puedes abrir una meta de ahorro por lo que te falta: tienes cuenta, te falta y no la tienes abierta.</summary>
        public static bool CanSave(ContentDatabase content, Character player, decimal shortfall) =>
            MortgageRules.CanDecide(player) && shortfall > 0 && player.Account != null && Definition(content, player) != null && Goal(content, player) == null;

        /// <summary>Abre la meta de ahorro para el pie, por lo que te falta, guardada donde conviene.</summary>
        public static SavingsGoal Save(World world, ContentDatabase content, Character player, decimal shortfall)
        {
            if (!CanSave(content, player, shortfall))
            {
                throw new InvalidOperationException("No se puede abrir la meta para el pie ahora.");
            }

            SavingsDefinition savings = SavingsRules.For(content, player)!;
            SavingsGoalKindDefinition kind = savings.Goal(Definition(content, player)!.Goal)!;
            SavingsProductDefinition product = savings.Product(kind.Product)!;
            int term = product.Kind == SavingsProductDefinition.Deposit ? product.TermsDays.Min() : 0;
            SavingsRules.Refusal refusal = SavingsRules.Open(world, content, player, kind.Id, product.Id, term, shortfall, out SavingsGoal? goal);
            if (refusal != SavingsRules.Refusal.None || goal == null)
            {
                throw new InvalidOperationException("El banco no abrió la meta: " + refusal);
            }

            return goal;
        }

        /// <summary>
        /// En cuántos meses juntas lo que te falta apartando lo más que deja el banco de tu sueldo
        /// (el 20 % en Chile), o null si no tienes sueldo.
        /// </summary>
        public static int? MonthsToSave(ContentDatabase content, Character player, decimal shortfall)
        {
            decimal net = player.LastPayslip?.Net ?? 0;
            List<double>? rates = SavingsRules.For(content, player)?.AsideRates;
            double rate = rates == null || rates.Count == 0 ? 0 : rates.Max();
            decimal monthly = net * (decimal)rate;
            return monthly <= 0 || player.Job == null ? (int?)null : (int)Math.Ceiling(shortfall / monthly);
        }
    }
}
