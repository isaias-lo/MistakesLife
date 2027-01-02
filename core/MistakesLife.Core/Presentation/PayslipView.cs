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
        public PayslipView(string title, string heading, string grossLabel, IReadOnlyList<MoneyLineView> lines, string netLabel, string discountsNote)
        {
            Title = title;
            Heading = heading;
            GrossLabel = grossLabel;
            Lines = lines;
            NetLabel = netLabel;
            DiscountsNote = discountsNote;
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

        /// <summary>Cuánto se llevan los descuentos: "Los descuentos son el 18 % de tu sueldo bruto".</summary>
        public string DiscountsNote { get; }

        /// <summary>"Tu sueldo en Chile"; vacío si el país no tiene sus tramos de ingresos.</summary>
        public string CountryTitle { get; set; } = string.Empty;

        /// <summary>Qué parte de los que trabajan en el país gana menos que tú, de 0 a 1 (para la barra); -1 si no se compara.</summary>
        public double CountryShare { get; set; } = -1;

        /// <summary>"Ganas más que 6 de cada 10 trabajadores".</summary>
        public string CountryLabel { get; set; } = string.Empty;

        /// <summary>"Fuente: Encuesta Suplementaria de Ingresos 2025, INE".</summary>
        public string CountrySource { get; set; } = string.Empty;

        /// <summary>
        /// Tú hace cinco años (idea 27): 1 si hoy ganas más que entonces (ya descontada la inflación),
        /// -1 si ganas menos, 0 si lo mismo. Solo vale si <see cref="PastLabel"/> no está vacío.
        /// </summary>
        public int PastDirection { get; set; }

        /// <summary>"Hace 5 años ganabas $412.000; hoy $680.000". Vacío si hace cinco años no tenías sueldo.</summary>
        public string PastLabel { get; set; } = string.Empty;

        /// <summary>"Con la inflación, eso es $560.000 de hoy: ganas 21 % más".</summary>
        public string PastNote { get; set; } = string.Empty;
    }
}
