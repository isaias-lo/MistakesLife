using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Repactar el crédito con el banco (D7b-3d-3, idea 2 aprobada por Isaias el 12-12-2026). Con dividendos
    /// atrasados (o ya demandado, antes del remate) le pides al banco que lo atrasado quede dentro del crédito; eliges
    /// si alargarlo unos años para que la cuota baje, y ves cuánto pagas de más en total antes de pedirlo. El banco no
    /// está obligado: contesta una vez al mes y acepta menos si ya te demandó. Si acepta, quedas al día, el juicio se
    /// termina y la mora y las costas entran al crédito.
    /// </summary>
    public static class MortgageRescheduleRules
    {
        /// <summary>Lo que anota el diario cuando el banco acepta (correo del banco).</summary>
        public const string RescheduledJournal = "diario.remate.repactado";

        /// <summary>Lo que anota el diario cuando el banco dice que no (correo del banco).</summary>
        public const string RefusedJournal = "diario.remate.repactar_no";

        /// <summary>Por qué no puedes pedir repactar ahora.</summary>
        public enum Refusal
        {
            None,
            NotLate,
            NoJob,
            AskedThisMonth,
            RecentlyRescheduled,
            TooOld,
        }

        public static MortgageRescheduleDefinition? Definition(ContentDatabase content, Character player) =>
            HomeForeclosureRules.Definition(content, player)?.Reschedule;

        /// <summary>Si el país deja repactar y tienes un crédito atrasado (o en juicio) que todavía no se remata.</summary>
        public static bool Applies(ContentDatabase content, Character player)
        {
            HomeForeclosure? lawsuit = player.Home?.Foreclosure;
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            return Definition(content, player) != null && debt != null && lawsuit?.Auctioned != true
                && (debt.MonthsLate > 0 || lawsuit?.Sued == true);
        }

        /// <summary>Por qué no puedes pedir repactar hoy (None si puedes).</summary>
        public static Refusal WhyNot(World world, ContentDatabase content, Character player)
        {
            MortgageRescheduleDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            if (definition == null || home == null || !Applies(content, player))
            {
                return Refusal.NotLate;
            }

            if (definition.NeedsJob && player.Job == null)
            {
                return Refusal.NoJob;
            }

            if (home.RescheduleAskedWeek is int asked && SameMonth(new GameDate(asked), world.Date))
            {
                return Refusal.AskedThisMonth;
            }

            if (home.RescheduledWeek is int done && world.Date.TotalWeeks - done < Weeks(definition.MonthsBetween))
            {
                return Refusal.RecentlyRescheduled;
            }

            return Options(world, content, player).Count == 0 ? Refusal.TooOld : Refusal.None;
        }

        /// <summary>Los años que puedes sumar (los del país que te dejan terminar de pagar antes de la edad máxima).</summary>
        public static IReadOnlyList<int> Options(World world, ContentDatabase content, Character player)
        {
            MortgageRescheduleDefinition? definition = Definition(content, player);
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            if (definition == null || debt == null)
            {
                return Array.Empty<int>();
            }

            double age = player.AgeInWeeks(world.Date) / (double)GameDate.WeeksPerYear;
            return definition.ExtraYears.Where(y => (definition.MaxTermShare <= 0 || 12 * y <= definition.MaxTermShare * debt.TotalInstallments)
                && age + ((debt.RemainingInstallments + (12 * y)) / 12.0) <= definition.MaxAgeAtEnd).ToList();
        }

        /// <summary>Lo que quedaría a deber en el crédito: el saldo, más la mora y las costas si ya te demandaron.</summary>
        public static decimal NewBalance(ContentDatabase content, Character player)
        {
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            HomeForeclosure? lawsuit = player.Home?.Foreclosure;
            decimal extra = lawsuit != null && lawsuit.Sued ? lawsuit.Penalty + lawsuit.Costs : 0;
            return debt == null ? 0 : debt.Balance + extra;
        }

        /// <summary>Cómo quedaría el crédito alargándolo <paramref name="years"/> años, o null sin crédito.</summary>
        public static MortgageRescheduleQuote? Quote(ContentDatabase content, Character player, int years)
        {
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            DebtTypeDefinition? type = debt == null ? null : content.GetCountry(player.Residence!.CountryId).Economy?.Debts?.Type(debt.TypeId);
            if (debt == null || type == null)
            {
                return null;
            }

            int months = debt.RemainingInstallments + (12 * years);
            var after = new Debt(debt.TypeId, NewBalance(content, player), months, debt.PriceIndex) { AnnualRate = debt.AnnualRate };
            var now = new Debt(debt.TypeId, NewBalance(content, player), debt.RemainingInstallments, debt.PriceIndex) { AnnualRate = debt.AnnualRate };
            decimal installment = DebtSystem.InstallmentOf(after, type);
            decimal extra = Math.Max(0, (installment * months) - (DebtSystem.InstallmentOf(now, type) * debt.RemainingInstallments));
            return new MortgageRescheduleQuote(years, installment, extra, months);
        }

        /// <summary>Si el banco aceptaría este mes. Sale de la semilla (la misma respuesta todo el mes).</summary>
        public static bool Accepts(World world, ContentDatabase content, Character player)
        {
            MortgageRescheduleDefinition? definition = Definition(content, player);
            if (definition == null)
            {
                return false;
            }

            bool sued = player.Home?.Foreclosure?.Sued == true;
            int month = (world.Date.Year * 12) + world.Date.Month;
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash("repactar." + month.ToString(CultureInfo.InvariantCulture) + "." + player.Id.ToString(CultureInfo.InvariantCulture)));
            return random.Chance(sued ? definition.AcceptsSued : definition.Accepts);
        }

        /// <summary>
        /// Le pides al banco repactar alargando el crédito <paramref name="years"/> años. Devuelve si aceptó. Si
        /// acepta: quedas al día, lo que se debía y (si te demandó) la mora y las costas quedan en el crédito, y el
        /// juicio se termina. Si no, no puedes volver a pedir hasta el mes siguiente.
        /// </summary>
        public static bool Ask(World world, ContentDatabase content, Character player, int years)
        {
            OwnedHome? home = player.Home;
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            if (home == null || debt == null || WhyNot(world, content, player) != Refusal.None || !Options(world, content, player).Contains(years))
            {
                return false;
            }

            home.RescheduleAskedWeek = world.Date.TotalWeeks;
            if (!Accepts(world, content, player))
            {
                world.WriteJournal(player.Id, RefusedJournal);
                return false;
            }

            debt.Balance = NewBalance(content, player);
            debt.RemainingInstallments += 12 * years;
            debt.TotalInstallments += 12 * years;
            debt.MonthsLate = 0;
            home.Foreclosure = null;
            home.RescheduledWeek = world.Date.TotalWeeks;
            world.WriteJournal(player.Id, RescheduledJournal);
            return true;
        }

        private static bool SameMonth(GameDate a, GameDate b) => a.Year == b.Year && a.Month == b.Month;

        private static int Weeks(int months) => (int)Math.Round(months * GameDate.WeeksPerYear / 12.0);
    }
}
