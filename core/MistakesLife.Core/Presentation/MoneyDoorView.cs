namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Algo que puedes hacer con tu plata desde Tu dinero, dicho con un verbo y con adónde lleva. Si todavía no
    /// puedes, trae el requisito real en <see cref="Locked"/>.
    /// </summary>
    public sealed class MoneyDoorView
    {
        /// <summary>La ventanita para cambiar un gasto.</summary>
        public const string Spend = "gastar";

        /// <summary>Tu banco, o los bancos para elegir si no tienes cuenta.</summary>
        public const string Bank = "banco";

        /// <summary>La ventanita de lo que te entra.</summary>
        public const string Salary = "sueldo";

        /// <summary>El ahorro, dentro del banco.</summary>
        public const string Savings = "ahorro";

        /// <summary>Pedir un crédito, dentro del banco.</summary>
        public const string Loan = "credito";

        /// <summary>La app de empleo.</summary>
        public const string Jobs = "pega";

        /// <summary>Las tarjetas de crédito, dentro del banco.</summary>
        public const string Cards = "tarjetas";

        public MoneyDoorView(string target, string label, string note = "", string locked = "")
        {
            Target = target;
            Label = label;
            Note = note;
            Locked = locked;
        }

        public string Target { get; }

        public string Label { get; }

        /// <summary>Una línea con lo que encuentras ahí; vacía si no hace falta.</summary>
        public string Note { get; }

        /// <summary>Por qué todavía no puedes; vacío si se puede tocar.</summary>
        public string Locked { get; }
    }
}
