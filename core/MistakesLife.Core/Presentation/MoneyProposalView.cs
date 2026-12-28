namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una propuesta al mes (idea 4 de Tu dinero): la única cosa que más conviene mirar hoy según tu plata de
    /// verdad, con lo que cuesta dicho y el botón que la resuelve.
    /// </summary>
    public sealed class MoneyProposalView
    {
        public MoneyProposalView(string id, string title, string detail, MoneyDoorView door)
        {
            Id = id;
            Title = title;
            Detail = detail;
            Door = door;
        }

        /// <summary>Qué propuesta es ("atrasadas", "falta", "pega", "cuenta", "quieta", "meta", "ahorro").</summary>
        public string Id { get; }

        public string Title { get; }

        public string Detail { get; }

        /// <summary>El botón: su texto y adónde lleva.</summary>
        public MoneyDoorView Door { get; }

        /// <summary>La propuesta en una línea corta, para su fila: "Transporte: ahorras hasta $18.000 al mes".</summary>
        public string Short { get; set; } = string.Empty;

        /// <summary>El gasto que se abre directo, si la propuesta es cambiar uno; vacío si no.</summary>
        public string BudgetItemId { get; set; } = string.Empty;
    }
}
