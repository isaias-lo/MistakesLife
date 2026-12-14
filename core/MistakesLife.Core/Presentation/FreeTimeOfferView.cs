using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una forma de ganar tiempo pagando cada mes (12-12-2026): el gasto de tu presupuesto
    /// (súper a domicilio, ayuda en la casa) con sus opciones, y cuánto tiempo libre devuelve
    /// cada una. Se activa con <see cref="LifePresenter.SetBudgetOption"/>: rige el mes que viene
    /// y se cobra todos los meses, como cualquier gasto.
    /// </summary>
    public sealed class FreeTimeOfferView
    {
        public FreeTimeOfferView(BudgetItemView item, IReadOnlyDictionary<string, int> gains)
        {
            Item = item;
            Gains = gains;
        }

        /// <summary>El gasto con sus opciones, precios, lo que ganas y lo que pierdes.</summary>
        public BudgetItemView Item { get; }

        /// <summary>Cuántos tiempos libres devuelve cada opción (por su id; 0 si nada).</summary>
        public IReadOnlyDictionary<string, int> Gains { get; }

        /// <summary>Lo que devuelve esa opción.</summary>
        public int GainOf(string optionId) => Gains.TryGetValue(optionId, out int gain) ? gain : 0;
    }
}
