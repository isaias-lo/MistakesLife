namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una forma de sacar el remedio de la receta (D8-E1c, idea 29), ya traducida: bioequivalente,
    /// de marca o farmacia popular, con el precio de la caja y por qué conviene o no.
    /// </summary>
    public sealed class MedicineChoiceView
    {
        public MedicineChoiceView(string formId, string name, string detail, string price, bool canBuy, string note)
        {
            FormId = formId;
            Name = name;
            Detail = detail;
            Price = price;
            CanBuy = canBuy;
            Note = note;
        }

        /// <summary>La forma (<c>forma.bioequivalente</c>), para <see cref="LifePresenter.BuyMedicine"/>.</summary>
        public string FormId { get; }

        /// <summary>"Bioequivalente".</summary>
        public string Name { get; }

        /// <summary>"Sirve igual que el de marca: mismo remedio, misma dosis."</summary>
        public string Detail { get; }

        /// <summary>"$1.399".</summary>
        public string Price { get; }

        /// <summary>Si la puede comprar ahora.</summary>
        public bool CanBuy { get; }

        /// <summary>Por qué no la puede comprar ("No te alcanza"), o vacío.</summary>
        public string Note { get; }
    }
}
