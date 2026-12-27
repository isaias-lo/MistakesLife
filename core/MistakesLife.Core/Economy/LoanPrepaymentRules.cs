using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Pagar el crédito de consumo antes (idea 9 del banco por dentro, 26-12-2026): con la plata que te
    /// sobra adelantas una parte o todo. Las cuotas que quedan son las mismas, pero más chicas, y dejas de
    /// pagar el interés de lo que adelantaste. El banco cobra lo que la ley del país le permite.
    /// </summary>
    public static class LoanPrepaymentRules
    {
        public const string PaymentMovement = "movimiento.adelanto_credito";
        public const string FeeMovement = "movimiento.comision_adelanto";

        /// <summary>Las partes de la deuda que se ofrecen, además de pagarla entera.</summary>
        private static readonly decimal[] Shares = { 0.1m, 0.25m, 0.5m };

        /// <summary>
        /// Lo que podría adelantar hoy con la plata que tiene, de menos a más. Vacía si no tiene crédito, si
        /// está atrasado (primero hay que ponerse al día) o si no le alcanza.
        /// </summary>
        public static IReadOnlyList<LoanPrepayment> Options(ContentDatabase content, Character character)
        {
            var options = new List<LoanPrepayment>();
            LoanPrepaymentDefinition? rules = BankRules.BanksFor(content, character)?.Loan?.Prepayment;
            Debt? debt = DebtOf(content, character, out DebtTypeDefinition? type);
            if (rules == null || debt == null || type == null || debt.MonthsLate > 0 || debt.RemainingInstallments <= 1)
            {
                return options;
            }

            foreach (decimal share in Shares.Where(s => s >= (decimal)rules.MinShare))
            {
                options.Add(Quote(rules, debt, type, Round(debt.Balance * share), all: false));
            }

            options.Add(Quote(rules, debt, type, debt.Balance, all: true));
            return options.Where(o => o.Amount > 0 && o.Amount + o.Fee <= character.Money).ToList();
        }

        /// <summary>
        /// Adelanta esa cantidad (una de las que da <see cref="Options"/>). Devuelve lo que se hizo, o null si
        /// ya no se puede.
        /// </summary>
        public static LoanPrepayment? Pay(World world, ContentDatabase content, Character character, decimal amount)
        {
            LoanPrepayment? option = Options(content, character).FirstOrDefault(o => o.Amount == amount);
            Debt? debt = DebtOf(content, character, out _);
            if (option == null || debt == null)
            {
                return null;
            }

            character.Move(world.Date, PaymentMovement, -option.Amount, debt.TypeId);
            if (option.Fee > 0)
            {
                character.Move(world.Date, FeeMovement, -option.Fee, debt.TypeId);
            }

            debt.Balance -= option.Amount;
            if (option.All)
            {
                character.RemoveDebt(debt);
                world.WriteJournal(character.Id, DebtSystem.PaidOffJournal);
            }

            return option;
        }

        private static LoanPrepayment Quote(LoanPrepaymentDefinition rules, Debt debt, DebtTypeDefinition type, decimal amount, bool all)
        {
            double rate = debt.AnnualRate ?? type.AnnualRate;
            int passed = Math.Max(0, debt.TotalInstallments - debt.RemainingInstallments);
            bool free = all && rules.FreeAfterShare > 0 && passed >= rules.FreeAfterMonths && passed >= debt.TotalInstallments * rules.FreeAfterShare;
            decimal fee = free ? 0 : Round(amount * (decimal)((DebtSystem.MonthlyRateOf(debt, type) * rules.InterestMonths) + rules.Fee));
            decimal before = ConsumerLoanRules.Payments(debt.Balance, rate, debt.RemainingInstallments, out decimal now);
            decimal after = 0;
            decimal later = all ? 0 : ConsumerLoanRules.Payments(debt.Balance - amount, rate, debt.RemainingInstallments, out after);
            return new LoanPrepayment(amount, fee, all, now, after, before - later - amount - fee, debt.RemainingInstallments);
        }

        private static Debt? DebtOf(ContentDatabase content, Character character, out DebtTypeDefinition? type)
        {
            string? id = BankRules.BanksFor(content, character)?.Loan?.Debt;
            type = id == null || character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy?.Debts?.Type(id);
            return character.Debts.FirstOrDefault(d => d.TypeId == id && d.Balance > 0);
        }

        private static decimal Round(decimal amount) => Math.Round(amount, MidpointRounding.AwayFromZero);
    }
}
