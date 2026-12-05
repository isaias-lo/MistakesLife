using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un grupo de tu presupuesto (D6-3b): casa, comida, moverte, tú u otros.</summary>
    public sealed class BudgetGroupView
    {
        public BudgetGroupView(string title, IReadOnlyList<BudgetItemView> items)
        {
            Title = title;
            Items = items;
        }

        /// <summary>"CASA".</summary>
        public string Title { get; }

        public IReadOnlyList<BudgetItemView> Items { get; }

        /// <summary>El id del grupo ("casa", "moverte", "tu"...), para su color y su ícono.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Lo que se va al mes en este grupo ("$56.629"), o vacío si nada.</summary>
        public string AmountLabel { get; set; } = string.Empty;
    }
}
