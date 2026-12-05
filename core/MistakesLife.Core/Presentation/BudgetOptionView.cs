using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una opción de un gasto de tu presupuesto (D6-3b), por ejemplo "Cuidando" en la luz, el
    /// agua y el gas: lo que cuesta al mes y, en verde y en rojo, lo que ganas y lo que pierdes
    /// con ella (lo que de verdad pasa en el juego, ver Economy.HouseholdChoiceRules).
    /// </summary>
    public sealed class BudgetOptionView
    {
        public BudgetOptionView(string id, string label, string priceLabel, IReadOnlyList<string> gains, IReadOnlyList<string> losses, bool selected)
        {
            Id = id;
            Label = label;
            PriceLabel = priceLabel;
            Gains = gains;
            Losses = losses;
            Selected = selected;
        }

        /// <summary>El id de la opción (el que se pasa a LifePresenter.SetBudgetOption).</summary>
        public string Id { get; }

        /// <summary>El nombre corto, para el botón: "Cuidando", "Bus y metro".</summary>
        public string Label { get; }

        /// <summary>Lo que cuesta al mes: "$90.070".</summary>
        public string PriceLabel { get; }

        /// <summary>Lo que ganas (en verde): "Ahorras $44.620 al mes", "Casa templada todo el año".</summary>
        public IReadOnlyList<string> Gains { get; }

        /// <summary>Lo que pierdes (en rojo): "De junio a agosto pasas frío...", "$4.400 más al mes".</summary>
        public IReadOnlyList<string> Losses { get; }

        /// <summary>Si es la que tienes hoy.</summary>
        public bool Selected { get; }

        /// <summary>Lo que cambia al año frente a lo que tienes hoy ("$88.512 al año"), o vacío si es igual o es la tuya.</summary>
        public string YearLabel { get; set; } = string.Empty;

        /// <summary>Si es la opción que pediste y empieza el mes que viene.</summary>
        public bool Pending { get; set; }
    }
}
