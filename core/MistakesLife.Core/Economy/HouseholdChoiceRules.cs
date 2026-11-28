using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Lo que le dan y le quitan al jugador los gastos del mes que eligió (D6-3): los
    /// servicios que paga (luz y gas, transporte, celular, internet, gastos personales) y la
    /// compra del súper. Se suma a lo que aporta su horario: el ánimo, la mente, la salud y la
    /// energía se mueven igual que con una actividad más, y el cariño con sus amistades.
    /// Solo cuenta lo que de verdad se cobra ese mes (ver <see cref="ExpenseSystem"/>).
    /// </summary>
    public static class HouseholdChoiceRules
    {
        /// <summary>Lo que suman sus gastos en eso (por ejemplo, "energia") en el mes de hoy.</summary>
        public static int Total(World world, ContentDatabase content, Character character, string key)
        {
            if (character.Residence == null)
            {
                return 0;
            }

            ExpensesDefinition? rules = content.GetCountry(character.Residence.CountryId).Economy?.Expenses;
            if (rules == null || character.AgeInYears(world.Date) < rules.FromAge)
            {
                return 0;
            }

            int month = world.Date.Month;
            int total = 0;
            if (character.GroceryBasketId != null && character.HasFlag(HousingRules.LivesOnOwnFlag))
            {
                GroceryBasketDefinition? basket = GroceryRules.RulesFor(content, character)?.Basket(character.GroceryBasketId);
                total += basket?.Contribution(key, month) ?? 0;
            }

            EventScope? scope = null;
            foreach (ServiceDefinition service in ServiceRules.ServicesFor(content, character))
            {
                if (!character.Services.TryGetValue(service.Id, out string? optionId))
                {
                    continue;
                }

                ServiceOptionDefinition? option = service.Option(optionId);
                int value = option?.Contribution(key, month) ?? 0;
                if (value == 0)
                {
                    continue;
                }

                if (service.CompiledConditions != null)
                {
                    scope ??= new EventScope(world, content, character, null, readOnly: true);
                    if (!service.CompiledConditions.IsTrue(scope))
                    {
                        continue;
                    }
                }

                total += value;
            }

            return total;
        }
    }
}
