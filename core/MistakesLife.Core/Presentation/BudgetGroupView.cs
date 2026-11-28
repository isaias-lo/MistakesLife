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
    }
}
