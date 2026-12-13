using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu casa (D7b-3a, sección Casa aprobada por Isaias el 06-12-2026: https://claude.ai/artifact/RDstwRXZU2V2XBrjCjZ9Dy):
    /// la casa que es tuya, lo que vale hoy (un rango), cuánto es tuyo y cuánto del banco, y lo que paga
    /// un dueño (dividendo, contribuciones o ABL).
    /// </summary>
    public sealed class OwnedHomeView
    {
        public OwnedHomeView(string title, string typeId, string formId, string classId, string valueLabel, string rangeLabel, float equityShare,
            string mineLabel, string bankLabel, string livesLabel, IReadOnlyList<ProfileRowView> rows, IReadOnlyList<ProfileRowView> neighbors)
        {
            Title = title;
            TypeId = typeId;
            FormId = formId;
            Class = classId;
            ValueLabel = valueLabel;
            RangeLabel = rangeLabel;
            EquityShare = equityShare;
            MineLabel = mineLabel;
            BankLabel = bankLabel;
            LivesLabel = livesLabel;
            Rows = rows;
            Neighbors = neighbors;
        }

        /// <summary>"Casa pareada de 2 pisos · Maipú".</summary>
        public string Title { get; }

        /// <summary>"vivienda.casa_pareada" (para la foto 3D del interior).</summary>
        public string TypeId { get; }

        /// <summary>"vivienda.casa" (para la foto 3D).</summary>
        public string FormId { get; }

        /// <summary>"baja", "media" o "alta" (para la foto 3D).</summary>
        public string Class { get; }

        /// <summary>Lo que vale hoy, en la unidad del país: "UF 3.420" (el número grande).</summary>
        public string ValueLabel { get; }

        /// <summary>"Entre UF 3.250 y UF 3.590 · la compraste en UF 3.230".</summary>
        public string RangeLabel { get; }

        /// <summary>Qué parte de la casa es tuya, de 0 a 1 (la barra amarilla).</summary>
        public float EquityShare { get; }

        /// <summary>"Tuyo: $38.900.000 (27 %)".</summary>
        public string MineLabel { get; }

        /// <summary>"Del banco: $102.500.000" o "Sin deuda: es toda tuya".</summary>
        public string BankLabel { get; }

        /// <summary>"Vives aquí", "Te mudas en marzo del año 31" o "No vives aquí".</summary>
        public string LivesLabel { get; }

        /// <summary>Lo que paga un dueño y cómo va el mercado: dividendo, años que quedan, contribuciones, avalúo, alza del año.</summary>
        public IReadOnlyList<ProfileRowView> Rows { get; }

        /// <summary>Tus vecinos de la casa (D7a-5c / D7b-2a-4).</summary>
        public IReadOnlyList<ProfileRowView> Neighbors { get; }

        /// <summary>El valor en la otra moneda, chico al lado (UF en Chile, pesos en Argentina), o vacío.</summary>
        public string ValueSmall { get; set; } = string.Empty;

        /// <summary>Qué es la unidad del país (la UF), para quien no es de ahí; o vacío.</summary>
        public string UnitNote { get; set; } = string.Empty;

        /// <summary>La tira de dividendos del año (D7b-3c, Tu casa con vida): ✓ pagado, "!" atrasado, inicial lo que viene.</summary>
        public string DividendsTitle { get; set; } = string.Empty;

        public IReadOnlyList<RentMonthView> Dividends { get; set; } = new List<RentMonthView>();

        /// <summary>Lo que dice la puerta de Arrendarla y la de Venderla (vacío si el país no lo tiene).</summary>
        public string RentDoor { get; set; } = string.Empty;

        public string RentDoorFact { get; set; } = string.Empty;

        public string SellDoor { get; set; } = string.Empty;

        public string SellDoorFact { get; set; } = string.Empty;

        /// <summary>Si la puerta de Venderla pide atención (ofertas o alguien que quiere comprar).</summary>
        public bool SellDoorAlert { get; set; }
    }
}
