using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Fase de sistemas, después de <see cref="EconomySystem"/>: al empezar cada
    /// mes, quien tiene trabajo recibe su sueldo. Si ya tocaba, primero se
    /// reajusta a los precios de hoy; luego se calcula la liquidación con las
    /// reglas de su país y el líquido se suma a su dinero.
    /// </summary>
    public sealed class PayrollSystem : IWeeklySystem
    {
        /// <summary>El movimiento de la cartola con el sueldo líquido del mes.</summary>
        public const string SalaryMovement = "movimiento.remuneracion";

        public const string SystemId = "sistema.sueldos";

        private readonly ContentDatabase _content;

        public PayrollSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            if (!context.Date.IsFirstWeekOfMonth)
            {
                return;
            }

            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Job != null).OrderBy(c => c.Id))
            {
                if (character.Residence == null)
                {
                    continue;
                }

                EconomyDefinition? rules = _content.GetCountry(character.Residence.CountryId).Economy;
                CountryEconomy? economy = world.EconomyOf(character.Residence.CountryId);
                if (rules == null || economy == null)
                {
                    continue;
                }

                Job job = character.Job!;
                job.AdvanceMonth(economy.PriceIndex, rules.Salaries?.AdjustmentMonths ?? 12);
                // Con un plan de salud privado, el empleador descuenta el plan completo.
                HealthCareDefinition? health = rules.HealthCare;
                HealthPlanDefinition? plan = health == null ? null : HealthCareRules.PlanOf(health, character);
                decimal planPrice = plan == null ? 0 : PayrollCalculator.ToToday(HealthCareRules.PlanPrice(health!, plan, character.AgeInYears(context.Date)), economy.PriceIndex);
                // Los días con licencia médica no los paga el empleador (D8-2a): los paga el subsidio, aparte.
                // Donde los paga el empleador (Argentina, D8-2d), el sueldo sigue completo en los meses pagados.
                decimal gross = job.Salary + job.VariablePay;
                int daysOff = Health.SickLeaveRules.UnpaidDaysLastMonth(world, _content, character, context.Date);
                if (daysOff > 0)
                {
                    gross = Math.Round(gross * (Health.SickLeaveRules.DaysPerMonth - daysOff) / Health.SickLeaveRules.DaysPerMonth, MidpointRounding.AwayFromZero);
                }

                Payslip payslip = PayrollCalculator.Compute(context.Date, job.Kind, gross, rules.Payroll, economy.PriceIndex,
                    health?.DeductionId, health?.ExtraDeductionId, planPrice);
                character.Move(context.Date, SalaryMovement, payslip.Net, world.CompanyById(job.CompanyId)?.NameId ?? "");
                character.LastPayslip = payslip;
                character.AddIncome(context.Date.Year, payslip);
            }
        }
    }
}
