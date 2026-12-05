using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu liquidación de sueldo (D15-3h, idea 4 aprobada por Isaias el 03-12-2026): el papel que
    /// te entrega tu empresa cada mes, con el sueldo bruto, cada descuento de ley y el líquido.
    /// Solo muestra lo que el núcleo de verdad descontó (Economy.Payslip).
    /// </summary>
    public sealed class PayslipView
    {
        public PayslipView(string title, string heading, string grossLabel, IReadOnlyList<MoneyLineView> lines, string netLabel, string daysNote)
        {
            Title = title;
            Heading = heading;
            GrossLabel = grossLabel;
            Lines = lines;
            NetLabel = netLabel;
            DaysNote = daysNote;
        }

        /// <summary>"Liquidación de sueldo".</summary>
        public string Title { get; }

        /// <summary>Empresa, mes, tu nombre y tu cargo: "Nodo Austral · enero · Vicente Flores · Junior".</summary>
        public string Heading { get; }

        /// <summary>El sueldo bruto: "$1.620.000".</summary>
        public string GrossLabel { get; }

        /// <summary>Cada descuento con su nombre y su monto ("-$113.400").</summary>
        public IReadOnlyList<MoneyLineView> Lines { get; }

        /// <summary>Lo que te depositan: "$1.316.250".</summary>
        public string NetLabel { get; }

        /// <summary>Cuánto se llevan los descuentos: "Los descuentos son 6 días de tu sueldo".</summary>
        public string DaysNote { get; }
    }
}
