using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Reglas para cambiar un gasto de tu presupuesto (D15-3h2, decisión de Isaias del
    /// 04-12-2026): cada cambio rige desde el mes siguiente y cada gasto se puede cambiar una
    /// sola vez al mes, como un plan de celular o el pase del transporte en la vida real.
    /// El cambio pedido queda esperando en <see cref="Character.PendingBudget"/> y empieza
    /// cuando se cobran los gastos del mes (<see cref="ExpenseSystem"/>). Lo que deciden los
    /// momentos de la vida (irte de la casa, un hijo que entra al colegio) sigue rigiendo al tiro.
    /// </summary>
    public static class BudgetRules
    {
        /// <summary>El id de la compra del súper como gasto del presupuesto.</summary>
        public const string GroceryItem = "compra";

        /// <summary>Con qué empiezan las líneas del diario de un cambio del presupuesto.</summary>
        public const string JournalPrefix = "diario.presupuesto.";

        /// <summary>
        /// La línea del diario que deja pedir un cambio de ese gasto: "diario.presupuesto." más
        /// la última parte de su id ("servicio.celular" → "diario.presupuesto.celular").
        /// </summary>
        public static string JournalOf(string itemId) => JournalPrefix + itemId.Substring(itemId.LastIndexOf('.') + 1);

        /// <summary>
        /// El gasto del presupuesto al que pertenece esa opción: "compra" si es una compra del
        /// súper, el id del servicio si es de uno que se cambia en el presupuesto, o null.
        /// </summary>
        public static string? ItemOf(ContentDatabase content, Character character, string optionId)
        {
            if (GroceryRules.RulesFor(content, character)?.Basket(optionId) != null)
            {
                return GroceryItem;
            }

            ServiceDefinition? service = ServiceRules.ServiceOf(content, character, optionId);
            return service?.BudgetGroup == null ? null : service.Id;
        }

        /// <summary>La opción que rige hoy en ese gasto, o null si todavía no elige.</summary>
        public static string? Current(Character character, string itemId) =>
            itemId == GroceryItem
                ? character.GroceryBasketId
                : character.Services.TryGetValue(itemId, out string? optionId) ? optionId : null;

        /// <summary>Si ese gasto se puede cambiar este mes: no, si ya pidió un cambio que todavía no rige.</summary>
        public static bool CanChange(Character character, string itemId) => !character.PendingBudget.ContainsKey(itemId);

        /// <summary>
        /// El jugador pide esa opción. Si es la primera vez que elige ese gasto, rige al tiro
        /// (no había nada que cambiar). Si cambia lo que tenía, queda para el mes siguiente,
        /// se anota en su diario y ese gasto no se puede volver a tocar hasta que rija.
        /// </summary>
        public static BudgetRequest Request(World world, ContentDatabase content, Character character, string optionId)
        {
            string itemId = ItemOf(content, character, optionId)
                ?? throw new ArgumentException($"'{optionId}' no es un gasto que se cambie en el presupuesto.", nameof(optionId));
            string? current = Current(character, itemId);
            if (current == optionId)
            {
                return BudgetRequest.Same;
            }

            if (!CanChange(character, itemId))
            {
                throw new InvalidOperationException($"'{itemId}' ya se cambió este mes: el cambio pedido rige desde el mes siguiente.");
            }

            if (current == null)
            {
                Apply(world, content, character, itemId, optionId);
                return BudgetRequest.Applied;
            }

            character.PendingBudget[itemId] = optionId;
            world.WriteJournal(character.Id, JournalOf(itemId));
            return BudgetRequest.NextMonth;
        }

        /// <summary>
        /// Empieza el mes: los cambios pedidos pasan a regir, antes de cobrar. Un cambio cuya
        /// opción ya no existe donde vive (se fue del país) se pierde sin más.
        /// </summary>
        public static void ApplyPending(World world, ContentDatabase content, Character character)
        {
            foreach (KeyValuePair<string, string> change in character.PendingBudget.ToList())
            {
                character.PendingBudget.Remove(change.Key);
                if (ItemOf(content, character, change.Value) == change.Key)
                {
                    Apply(world, content, character, change.Key, change.Value);
                }
            }
        }

        private static void Apply(World world, ContentDatabase content, Character character, string itemId, string optionId)
        {
            if (itemId == GroceryItem)
            {
                GroceryRules.Choose(content, character, optionId);
            }
            else
            {
                ServiceRules.Contract(content, character, optionId);
            }

            character.BudgetSince[itemId] = world.Date.TotalWeeks;
        }
    }
}
