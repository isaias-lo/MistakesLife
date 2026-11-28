using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La línea de crédito (D6-2d): la deuda "deuda_por_deficit" de "economia.gastos" que pone lo
    /// que falta cuando un mes no alcanza la plata (ver <see cref="ExpenseSystem"/>), hasta su cupo.
    /// En un país con bancos, como en la vida real, solo la trae la cuenta que la da
    /// ("linea_veces_sueldo" del banco, la cuenta corriente) y su cupo sale del sueldo líquido. En un
    /// país sin bancos cargados, la tiene cualquiera, con el cupo de "cupo_deficit".
    /// </summary>
    public static class CreditLineRules
    {
        /// <summary>El tipo de deuda de la línea en su país, o null si su país no tiene.</summary>
        public static DebtTypeDefinition? Type(ContentDatabase content, Character character)
        {
            EconomyDefinition? economy = character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy;
            string? id = economy?.Expenses?.DeficitDebt;
            return id == null ? null : economy?.Debts?.Type(id);
        }

        /// <summary>A cuánto se redondea hacia abajo el cupo.</summary>
        public const decimal LimitStep = 10000;

        /// <summary>Si tiene línea de crédito: su país la tiene y, si hay bancos, su cuenta la trae.</summary>
        public static bool Has(ContentDatabase content, Character character)
        {
            if (Type(content, character) == null)
            {
                return false;
            }

            return BankRules.BanksFor(content, character) == null || (BankRules.BankOf(content, character)?.LineTimesIncome ?? 0) > 0;
        }

        /// <summary>
        /// El cupo de su línea en dinero de hoy, o null si no tiene tope (un país sin bancos y sin
        /// "cupo_deficit"). Sin línea, 0.
        /// </summary>
        public static decimal? Limit(ContentDatabase content, Character character, double priceIndex)
        {
            if (!Has(content, character))
            {
                return 0;
            }

            BankDefinition? bank = BankRules.BanksFor(content, character) == null ? null : BankRules.BankOf(content, character);
            if (bank != null)
            {
                // Sale del último sueldo que conoce el banco: si te quedas sin pega, la línea no se cierra de un día para otro.
                decimal net = System.Math.Max(0, character.LastPayslip?.Net ?? 0);
                return System.Math.Floor(net * (decimal)bank.LineTimesIncome / LimitStep) * LimitStep;
            }

            decimal? limit = content.GetCountry(character.Residence!.CountryId).Economy?.Expenses?.DeficitLimit;
            return limit == null ? (decimal?)null : PayrollCalculator.ToToday(limit.Value, priceIndex);
        }

        /// <summary>Lo que debe en la línea.</summary>
        public static decimal Used(ContentDatabase content, Character character)
        {
            DebtTypeDefinition? type = Type(content, character);
            return type == null ? 0 : character.Debts.Where(d => d.TypeId == type.Id).Sum(d => d.Balance);
        }
    }
}
