using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un gasto de tu presupuesto (D6-3b): su nombre, lo que pagas al mes y, si se cambia aquí,
    /// sus opciones con lo que ganas y lo que pierdes con cada una. El arriendo y lo que se
    /// cambia en otra parte (el colegio de los hijos) no traen opciones: traen una nota.
    /// </summary>
    public sealed class BudgetItemView
    {
        public BudgetItemView(string id, string label, string amountLabel, string note, IReadOnlyList<BudgetOptionView> options)
        {
            Id = id;
            Label = label;
            AmountLabel = amountLabel;
            Note = note;
            Options = options;
        }

        /// <summary>El id del servicio ("servicio.cuentas"), "compra" para el súper o el del arriendo.</summary>
        public string Id { get; }

        /// <summary>"Luz, agua y gas".</summary>
        public string Label { get; }

        /// <summary>Lo que pagas hoy al mes: "$90.070" (o "Sin elegir").</summary>
        public string AmountLabel { get; }

        /// <summary>Una nota chica: "tu contrato · se cambia en Dónde vives". Vacía si tiene opciones.</summary>
        public string Note { get; }

        /// <summary>Las opciones para elegir (vacío si no se cambia aquí).</summary>
        public IReadOnlyList<BudgetOptionView> Options { get; }
    }
}
