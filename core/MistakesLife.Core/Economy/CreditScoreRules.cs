using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Las reglas del puntaje del banco (D6-2a), con los números de "economia.bancos.puntaje".
    /// Nada se inventa: el puntaje sale de cómo pagas (meses seguidos al día y la cuota más
    /// atrasada), de cuánto de tu sueldo se va en cuotas, de los años con cuenta y de si estás en
    /// el registro de morosos. Cada mes se acerca al objetivo: sube de a poco y baja rápido.
    /// </summary>
    public static class CreditScoreRules
    {
        /// <summary>El puntaje más alto (Chile usa de 1 a 999).</summary>
        public const int Max = 999;

        /// <summary>
        /// Cuánto de su sueldo líquido se fue en cuotas el último mes (0,18 = 18 %). Sin sueldo y
        /// con cuotas, cuenta como todo el sueldo (1).
        /// </summary>
        public static double DebtShare(Character character)
        {
            if (character.LastDebtPayment <= 0)
            {
                return 0;
            }

            decimal net = character.Job != null && character.LastPayslip != null ? character.LastPayslip.Net : 0;
            return net <= 0 ? 1 : Math.Min(1, (double)(character.LastDebtPayment / net));
        }

        /// <summary>Cuántos meses lleva atrasada la cuota más atrasada (0 si está al día).</summary>
        public static int MonthsLate(Character character) =>
            character.Debts.Count == 0 ? 0 : character.Debts.Max(d => d.MonthsLate);

        /// <summary>Años enteros desde que abrió la cuenta.</summary>
        public static int YearsWithAccount(BankAccount account, GameDate today) =>
            today.WeeksSince(account.Opened) / GameDate.WeeksPerYear;

        /// <summary>El puntaje al que se acerca este mes, según cómo va su vida.</summary>
        public static int Target(CreditScoreDefinition rules, Character character, BankAccount account, GameDate today)
        {
            double target = rules.Initial
                + (Math.Min(account.MonthsOnTime, rules.MaxMonthsOnTime) * rules.PerMonthOnTime)
                + (Math.Min(YearsWithAccount(account, today), rules.MaxYearsWithAccount) * rules.PerYearWithAccount)
                - (MonthsLate(character) * rules.PerMonthLate);
            double over = DebtShare(character) - rules.MaxDebtShare;
            if (over > 0)
            {
                target -= Math.Round(over * 100) * rules.PerPointOverMax;
            }

            int result = Clamp((int)Math.Round(target));
            return character.Delinquent ? Math.Min(result, rules.MaxWhileDelinquent) : result;
        }

        /// <summary>El puntaje del mes que viene: se acerca al objetivo sin pasarse de lo que sube o baja en un mes.</summary>
        public static int Step(CreditScoreDefinition rules, int current, int target)
        {
            int change = target - current;
            change = Math.Max(-rules.MaxDropPerMonth, Math.Min(rules.MaxRisePerMonth, change));
            return Clamp(current + change);
        }

        /// <summary>El tramo en que cae un puntaje.</summary>
        public static CreditBandDefinition Band(CreditScoreDefinition rules, int score) =>
            rules.Bands.Last(b => b.From <= Math.Max(1, score));

        /// <summary>Un mes del puntaje: anota si pagó todo a tiempo y mueve el puntaje.</summary>
        public static void Month(CreditScoreDefinition rules, Character character, BankAccount account, GameDate today)
        {
            if (account.CreditScore == 0)
            {
                account.CreditScore = rules.Initial;
            }

            account.MonthsOnTime = MonthsLate(character) > 0 || character.Delinquent ? 0 : account.MonthsOnTime + 1;
            account.RecordScore(Step(rules, account.CreditScore, Target(rules, character, account, today)));
        }

        private static int Clamp(int score) => Math.Max(1, Math.Min(Max, score));
    }
}
