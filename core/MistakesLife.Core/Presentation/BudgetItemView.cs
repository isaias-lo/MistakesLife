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

        /// <summary>El gasto como pregunta ("¿Cómo te mueves?"), para la carta de elegir.</summary>
        public string Question { get; set; } = string.Empty;

        /// <summary>El emoji del gasto, o vacío si no tiene. Va siempre junto a su nombre.</summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>El nombre corto de lo que tienes hoy ("Prepago"), o vacío si no se elige aquí.</summary>
        public string CurrentLabel { get; set; } = string.Empty;

        /// <summary>Lo que te da lo que tienes hoy.</summary>
        public IReadOnlyList<string> Gains { get; set; } = new List<string>();

        /// <summary>Lo que te quita lo que tienes hoy.</summary>
        public IReadOnlyList<string> Losses { get; set; } = new List<string>();

        /// <summary>Hace cuánto vives así ("Elegido hace 8 meses"), o vacío si no se sabe.</summary>
        public string SinceLabel { get; set; } = string.Empty;

        /// <summary>Lo que pagas hoy como parte de tu sueldo ("el 5 % de tu sueldo"), o vacío sin sueldo.</summary>
        public string ShareLabel { get; set; } = string.Empty;

        /// <summary>El cambio que pediste y rige el mes que viene ("Desde febrero: Plan · $15.990"), o vacío.</summary>
        public string PendingLabel { get; set; } = string.Empty;

        /// <summary>Si este mes todavía se puede cambiar (un cambio al mes por gasto).</summary>
        public bool CanChange { get; set; }

        /// <summary>Por qué no se puede cambiar ahora ("Ya lo cambiaste este mes..."), o vacío.</summary>
        public string LockNote { get; set; } = string.Empty;
    }
}
