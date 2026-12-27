using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un producto de ahorro del banco (D6-3c): cuándo se puede sacar, cuánto tendrías en un año
    /// guardando lo del ejemplo y, en verde y en rojo, lo que ganas y lo que pierdes con él.
    /// </summary>
    public sealed class SavingsProductView
    {
        public SavingsProductView(string id, string name, string note, string yearLabel, IReadOnlyList<string> gains, IReadOnlyList<string> losses, IReadOnlyList<int> termsDays)
        {
            Id = id;
            Name = name;
            Note = note;
            YearLabel = yearLabel;
            Gains = gains;
            Losses = losses;
            TermsDays = termsDays;
        }

        /// <summary>El id del producto (ahorro.chile.deposito).</summary>
        public string Id { get; }

        /// <summary>"Depósito a plazo".</summary>
        public string Name { get; }

        /// <summary>"30, 90 o 365 días", "Sacas cuando quieras".</summary>
        public string Note { get; }

        /// <summary>Lo que tendrías en un año: "$1.228.000".</summary>
        public string YearLabel { get; }

        /// <summary>"+$23.457": lo que ganarías en un año.</summary>
        public string GainLabel { get; set; } = string.Empty;

        /// <summary>"Guardar en depósito a plazo".</summary>
        public string SaveLabel { get; set; } = string.Empty;

        /// <summary>Esa ganancia frente a la del que más gana, de 0 a 1: el alto de su barra.</summary>
        public float GainShare { get; set; }

        /// <summary>Lo que ganas (en verde).</summary>
        public IReadOnlyList<string> Gains { get; }

        /// <summary>Lo que pierdes (en rojo).</summary>
        public IReadOnlyList<string> Losses { get; }

        /// <summary>Solo el depósito: los plazos que se pueden elegir, en días; vacío en los demás.</summary>
        public IReadOnlyList<int> TermsDays { get; }
    }
}
