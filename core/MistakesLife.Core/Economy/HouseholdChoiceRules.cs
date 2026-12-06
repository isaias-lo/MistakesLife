using System.Collections.Generic;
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
            int month = world.Date.Month;
            int total = 0;
            foreach (ActiveChoice choice in Active(world, content, character))
            {
                total += choice.Choice.Contribution(key, month);
            }

            return total;
        }

        /// <summary>
        /// Los gastos elegidos que de verdad cuentan este mes y mueven algo (ánimo, mente, salud,
        /// energía o cariño): la compra del súper si vive por su cuenta y cada servicio que paga.
        /// Es lo que suma <see cref="Total"/>, uno por uno, para que el jugador vea de dónde viene
        /// cada cosa (D15-5, "estados con su causa").
        /// </summary>
        public static IReadOnlyList<ActiveChoice> Active(World world, ContentDatabase content, Character character)
        {
            var active = new List<ActiveChoice>();
            if (character.Residence == null)
            {
                return active;
            }

            ExpensesDefinition? rules = content.GetCountry(character.Residence.CountryId).Economy?.Expenses;
            if (rules == null || character.AgeInYears(world.Date) < rules.FromAge)
            {
                return active;
            }

            int month = world.Date.Month;
            if (character.GroceryBasketId != null && character.HasFlag(HousingRules.LivesOnOwnFlag))
            {
                GroceryBasketDefinition? basket = GroceryRules.RulesFor(content, character)?.Basket(character.GroceryBasketId);
                if (basket != null && Moves(basket, month))
                {
                    active.Add(new ActiveChoice(BudgetRules.GroceryItem, basket.Id, basket));
                }
            }

            EventScope? scope = null;
            foreach (ServiceDefinition service in ServiceRules.ServicesFor(content, character))
            {
                if (!character.Services.TryGetValue(service.Id, out string? optionId))
                {
                    continue;
                }

                ServiceOptionDefinition? option = service.Option(optionId);
                if (option == null || !Moves(option, month))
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

                active.Add(new ActiveChoice(service.Id, option.Id, option));
            }

            return active;
        }

        private static bool Moves(HouseholdChoiceDefinition choice, int month)
        {
            foreach (string key in HouseholdChoiceDefinition.Contributions)
            {
                if (choice.Contribution(key, month) != 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
