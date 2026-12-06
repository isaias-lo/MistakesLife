using MistakesLife.Core.Content;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un gasto del presupuesto que este mes mueve algo de la vida del jugador: qué gasto es
    /// (el servicio o "compra"), qué opción eligió y lo que esa opción da y quita.
    /// </summary>
    public sealed class ActiveChoice
    {
        public ActiveChoice(string itemId, string optionId, HouseholdChoiceDefinition choice)
        {
            ItemId = itemId;
            OptionId = optionId;
            Choice = choice;
        }

        /// <summary>El gasto: el id del servicio o <see cref="BudgetRules.GroceryItem"/>.</summary>
        public string ItemId { get; }

        /// <summary>La opción que eligió (su id, que también es su nombre en las tablas de idioma).</summary>
        public string OptionId { get; }

        public HouseholdChoiceDefinition Choice { get; }
    }
}
