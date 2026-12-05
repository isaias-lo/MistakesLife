namespace MistakesLife.Core.Presentation
{
    /// <summary>Un tramo del anillo de tu sueldo (D15-3h2): un grupo de gasto, lo apartado o lo que te queda.</summary>
    public sealed class BudgetSliceView
    {
        /// <summary>El id del tramo de lo que te queda del sueldo.</summary>
        public const string LeftId = "queda";

        public BudgetSliceView(string id, string label, double share)
        {
            Id = id;
            Label = label;
            Share = share;
        }

        /// <summary>El grupo ("casa", "moverte"...), "ahorro" o "queda".</summary>
        public string Id { get; }

        /// <summary>"Moverte 3 %".</summary>
        public string Label { get; }

        /// <summary>Su parte del sueldo, de 0 a 1. Todos los tramos suman 1.</summary>
        public double Share { get; }
    }
}
