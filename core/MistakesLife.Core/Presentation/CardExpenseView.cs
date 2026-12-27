namespace MistakesLife.Core.Presentation
{
    /// <summary>Un gasto del mes que se puede pagar con la tarjeta de crédito (D6-2c).</summary>
    public sealed class CardExpenseView
    {
        public CardExpenseView(string key, string label, string amountLabel, bool onCard)
        {
            Key = key;
            Label = label;
            AmountLabel = amountLabel;
            OnCard = onCard;
        }

        /// <summary>La clave, para elegirlo con <see cref="LifePresenter.SetCardExpense"/>.</summary>
        public string Key { get; }

        /// <summary>"Celular: plan mensual".</summary>
        public string Label { get; }

        /// <summary>"$18.990" (lo del último mes).</summary>
        public string AmountLabel { get; }

        /// <summary>El grupo del gasto (casa, comida, tu...), para su ícono.</summary>
        public string Group { get; set; } = "otros";

        /// <summary>"Sí" o "No": si va en la tarjeta (nunca solo el color).</summary>
        public string AnswerLabel { get; set; } = string.Empty;

        /// <summary>Si ya lo pagas con la tarjeta.</summary>
        public bool OnCard { get; }
    }
}
