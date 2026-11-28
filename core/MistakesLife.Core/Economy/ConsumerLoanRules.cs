using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El crédito de consumo que el jugador pide en su banco (D6-2b), con las reglas de
    /// "economia.bancos.consumo". Nada se inventa: el banco mira lo mismo que en la vida real, en
    /// este orden: si estás en el registro de morosos, si tienes cuotas atrasadas, si tienes un
    /// sueldo que se pueda demostrar (con contrato o boletas), cuánto llevas en tu trabajo, tu
    /// puntaje, cuánto presta ese banco y si la cuota, junto a lo que ya pagas, cabe en la parte
    /// de tu sueldo que acepta. Si no cabe, te ofrece lo más que sí te prestaría.
    /// </summary>
    public static class ConsumerLoanRules
    {
        /// <summary>El movimiento de la cartola cuando llega la plata prestada.</summary>
        public const string LoanMovement = "movimiento.prestamo";

        /// <summary>A cuánto se redondea hacia abajo lo que el banco ofrece cuando no presta lo pedido.</summary>
        public const decimal OfferStep = 10000;

        /// <summary>Por qué el banco no presta (o <see cref="None"/> si presta).</summary>
        public enum Refusal
        {
            None,

            /// <summary>Está en el registro de morosos (DICOM).</summary>
            Registry,

            /// <summary>Tiene alguna cuota atrasada.</summary>
            Late,

            /// <summary>No tiene un sueldo que pueda demostrar (sin trabajo o informal).</summary>
            NoIncome,

            /// <summary>Lleva menos meses en su trabajo de los que pide el banco.</summary>
            Seniority,

            /// <summary>Su puntaje es más bajo del que pide el banco.</summary>
            Score,

            /// <summary>Ese banco no da créditos de consumo.</summary>
            NoLoans,

            /// <summary>Pide más de lo que presta ese banco.</summary>
            BankLimit,

            /// <summary>Pide menos que el monto mínimo.</summary>
            Minimum,

            /// <summary>La cuota, junto a lo que ya paga, se lleva más de la parte del sueldo que acepta el banco.</summary>
            Installment,
        }

        /// <summary>
        /// Simula el crédito: cuánto pagaría de cuota y en total, y qué contestaría el banco hoy.
        /// El monto va en dinero de hoy. Null si no tiene cuenta o su país no tiene el crédito cargado.
        /// </summary>
        public static LoanQuote? Quote(World world, ContentDatabase content, Character character, decimal amount, int months)
        {
            BanksDefinition? banks = BankRules.BanksFor(content, character);
            ConsumerLoanDefinition? loan = banks?.Loan;
            BankDefinition? bank = BankRules.BankOf(content, character);
            DebtsDefinition? debts = character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy?.Debts;
            DebtTypeDefinition? type = loan == null ? null : debts?.Type(loan.Debt);
            if (loan == null || bank == null || type == null || character.Account == null)
            {
                return null;
            }

            if (!loan.Terms.Contains(months))
            {
                throw new ArgumentException($"El crédito no se da en {months} cuotas.", nameof(months));
            }

            double index = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            double taxRate = Math.Min(loan.MaxTax, loan.TaxPerMonth * months);
            decimal tax = Round(amount * (decimal)taxRate);
            decimal previous = character.Debts.Where(d => d.TypeId == type.Id).Sum(d => d.Balance);
            decimal total = Payments(previous + amount + tax, type.AnnualRate, months, out decimal installment);
            decimal otherDues = MonthlyDue(character, debts!, index, type.Id);
            decimal net = Net(character);
            decimal minimum = PayrollCalculator.ToToday(loan.Amounts[0], index);
            decimal bankMax = PayrollCalculator.ToToday(bank.LoanMax, index);
            decimal fits = net * (decimal)loan.MaxDebtShare - otherDues;

            Refusal refusal = Refusal.None;
            decimal offer = 0;
            if (character.Delinquent)
            {
                refusal = Refusal.Registry;
            }
            else if (character.Debts.Any(d => d.MonthsLate > 0))
            {
                refusal = Refusal.Late;
            }
            else if (character.Job == null || character.Job.Kind == JobKind.Informal || net <= 0)
            {
                refusal = Refusal.NoIncome;
            }
            else if (character.Job.MonthsInJob < loan.MinMonthsInJob)
            {
                refusal = Refusal.Seniority;
            }
            else if (CreditScoreOf(banks!, character) < bank.LoanMinScore)
            {
                refusal = Refusal.Score;
            }
            else if (bank.LoanMax <= 0)
            {
                refusal = Refusal.NoLoans;
            }
            else if (amount < minimum)
            {
                refusal = Refusal.Minimum;
            }
            else if (amount > bankMax)
            {
                refusal = Refusal.BankLimit;
                offer = Math.Min(Math.Floor(bankMax / OfferStep) * OfferStep, MostThatFits(fits, previous, type.AnnualRate, months, taxRate));
            }
            else if (installment > fits)
            {
                refusal = Refusal.Installment;
                offer = Math.Min(Math.Floor(bankMax / OfferStep) * OfferStep, MostThatFits(fits, previous, type.AnnualRate, months, taxRate));
            }

            if (offer < minimum)
            {
                offer = 0;
            }

            return new LoanQuote(amount, months, tax, previous, installment, total, type.AnnualRate, net, otherDues, refusal, offer);
        }

        /// <summary>
        /// Pide el crédito: si el banco dice que sí, la plata llega a la cuenta y la deuda queda con
        /// esas cuotas (si ya tenía un crédito de consumo, se junta con él). Devuelve lo que contestó.
        /// </summary>
        public static LoanQuote Take(World world, ContentDatabase content, Character character, decimal amount, int months)
        {
            LoanQuote quote = Quote(world, content, character, amount, months)
                ?? throw new InvalidOperationException("No tiene cuenta o en su país no hay créditos de consumo.");
            if (quote.Refusal != Refusal.None)
            {
                return quote;
            }

            ConsumerLoanDefinition loan = BankRules.BanksFor(content, character)!.Loan!;
            double index = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            Debt? debt = character.Debts.FirstOrDefault(d => d.TypeId == loan.Debt);
            if (debt == null)
            {
                character.AddDebt(new Debt(loan.Debt, quote.Amount + quote.Tax, months, index));
            }
            else
            {
                debt.Balance += quote.Amount + quote.Tax;
                debt.RemainingInstallments = months;
            }

            character.Move(world.Date, LoanMovement, quote.Amount, loan.Debt);
            if (loan.ApprovedJournal != null)
            {
                world.WriteJournal(character.Id, loan.ApprovedJournal);
            }

            return quote;
        }

        /// <summary>
        /// Lo que paga al mes en sus deudas hoy: la cuota fija de cada una o el pago mínimo de las
        /// rotativas (tarjeta, línea), sin contar la deuda de ese tipo.
        /// </summary>
        public static decimal MonthlyDue(Character character, DebtsDefinition debts, double priceIndex, string except)
        {
            decimal total = 0;
            foreach (Debt debt in character.Debts.Where(d => d.Balance > 0 && d.TypeId != except))
            {
                DebtTypeDefinition? type = debts.Type(debt.TypeId);
                if (type == null)
                {
                    continue;
                }

                total += type.MinimumPaymentRate.HasValue
                    ? DebtSystem.MinimumPayment(debt.Balance, type, priceIndex)
                    : DebtSystem.Installment(debt.Balance, type.AnnualRate, debt.RemainingInstallments);
            }

            return total;
        }

        /// <summary>
        /// Lo que pagaría mes a mes una deuda nueva de ese monto, igual que la cobra
        /// <see cref="DebtSystem"/> (cada mes suma su interés y cobra la cuota de lo que queda).
        /// Devuelve el total y deja en <paramref name="first"/> la primera cuota.
        /// </summary>
        public static decimal Payments(decimal balance, double annualRate, int months, out decimal first)
        {
            decimal rate = (decimal)DebtSystem.MonthlyRate(annualRate);
            decimal total = 0;
            first = 0;
            for (int remaining = months; remaining >= 1 && balance > 0; remaining--)
            {
                balance = Round(balance * (1 + rate));
                decimal payment = DebtSystem.Installment(balance, annualRate, remaining);
                if (remaining == months)
                {
                    first = payment;
                }

                balance -= payment;
                total += payment;
            }

            return total;
        }

        /// <summary>Su sueldo líquido del último mes (0 sin trabajo).</summary>
        public static decimal Net(Character character) =>
            character.Job != null && character.LastPayslip != null ? Math.Max(0, character.LastPayslip.Net) : 0;

        /// <summary>Su puntaje en el banco (el inicial si recién abrió la cuenta).</summary>
        internal static int CreditScoreOf(BanksDefinition banks, Character character) =>
            character.Account!.CreditScore > 0 ? character.Account.CreditScore : banks.Score?.Initial ?? CreditScoreRules.Max;

        /// <summary>
        /// Lo más que le prestaría para que la cuota quepa en lo que le queda del sueldo, redondeado
        /// hacia abajo (sin contar lo que ya debe en ese crédito ni el impuesto).
        /// </summary>
        private static decimal MostThatFits(decimal fits, decimal previous, double annualRate, int months, double taxRate)
        {
            if (fits <= 0)
            {
                return 0;
            }

            double rate = DebtSystem.MonthlyRate(annualRate);
            // La primera cuota se calcula sobre lo prestado con un mes de interés.
            double principal = rate <= 0 ? (double)fits * months : (double)fits * (1 - Math.Pow(1 + rate, -months)) / rate / (1 + rate);
            double amount = (principal - (double)previous) / (1 + taxRate);
            if (amount <= 0)
            {
                return 0;
            }

            return Math.Floor((decimal)amount / OfferStep) * OfferStep;
        }

        private static decimal Round(decimal amount) => Math.Round(amount, MidpointRounding.AwayFromZero);
    }
}
