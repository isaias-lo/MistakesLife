using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un aviso de venta abierto en la app de casas (D7b-1a): la vivienda, el precio en la unidad
    /// del país y en pesos, lo que pagarías al mes, los gastos de compra y lo que piden los bancos,
    /// uno por uno, con si lo cumples.
    /// </summary>
    public sealed class HomeSaleDetailView
    {
        public HomeSaleDetailView(string id, string typeId, string formId, string classId, string title, string details, string priceLabel,
            string pesosLabel, string feesLabel, IReadOnlyList<HomeSaleLineView> lines, IReadOnlyList<RequirementView> requirements, string note)
        {
            Id = id;
            TypeId = typeId;
            FormId = formId;
            ClassId = classId;
            Title = title;
            Details = details;
            PriceLabel = priceLabel;
            PesosLabel = pesosLabel;
            FeesLabel = feesLabel;
            Lines = lines;
            Requirements = requirements;
            Note = note;
        }

        public string Id { get; }

        public string TypeId { get; }

        public string FormId { get; }

        public string ClassId { get; }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>"55 m² · 2 dormitorios · 1 baño · piso 4 · ...".</summary>
        public string Details { get; }

        /// <summary>"UF 2.370".</summary>
        public string PriceLabel { get; }

        /// <summary>"$97.975.800 hoy".</summary>
        public string PesosLabel { get; }

        /// <summary>"Gastos comunes $62.000" o vacío.</summary>
        public string FeesLabel { get; }

        /// <summary>Las cuentas del crédito: el pie, lo que presta el banco, el dividendo, qué parte del sueldo y los gastos de compra.</summary>
        public IReadOnlyList<HomeSaleLineView> Lines { get; }

        /// <summary>Lo que piden los bancos para comprarla con crédito, con si lo cumples.</summary>
        public IReadOnlyList<RequirementView> Requirements { get; }

        /// <summary>De dónde salen las cuentas: "Con 20 % de pie, a 25 años y 4,1 % al año. Los bancos responden cuando pidas el crédito."</summary>
        public string Note { get; }

        /// <summary>Si puede pedir una visita a esta casa ahora (D7b-1b).</summary>
        public bool CanSchedule { get; set; }

        /// <summary>"Ir a verla con el corredor · usa una tarde libre", o por qué no puede ("No te quedan tardes libres este mes").</summary>
        public string ScheduleLabel { get; set; } = string.Empty;

        /// <summary>Si es la casa que está viendo: en qué va y qué puede hacer. Null si no.</summary>
        public HomeVisitView? Visit { get; set; }
    }
}
