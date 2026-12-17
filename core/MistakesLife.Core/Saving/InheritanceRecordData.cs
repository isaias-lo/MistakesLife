using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una herencia que le tocó (herencia F2c), como se guarda.</summary>
    internal sealed class InheritanceRecordData
    {
        public int DeceasedId { get; set; }

        public int Week { get; set; }

        public decimal Cash { get; set; }

        public decimal PensionFund { get; set; }

        public decimal Home { get; set; }

        public decimal Debts { get; set; }

        public bool HadWill { get; set; }

        public int? ChosenId { get; set; }

        public int Heirs { get; set; }

        public bool ByRepresentation { get; set; }

        public decimal YourShare { get; set; }

        public bool HeldUntilAdult { get; set; }

        public bool Pending { get; set; }

        /// <summary>Lo que le tocó a cada heredero (null en guardados anteriores a la versión 102).</summary>
        public Dictionary<int, decimal>? Shares { get; set; }

        /// <summary>El índice de precios de esa semana (0 en guardados anteriores a la versión 102: se lee como 1).</summary>
        public double PriceIndex { get; set; }

        /// <summary>Tu parte de la casa en comunidad (0 en guardados anteriores a la versión 103).</summary>
        public decimal HomeShare { get; set; }

        /// <summary>Qué decidiste con la casa (null en guardados anteriores a la versión 103).</summary>
        public string? HomeChoice { get; set; }

        /// <summary>El recuerdo que te quedó (idea 13); null si ninguno.</summary>
        public string? Keepsake { get; set; }

        /// <summary>El testamento que firmó en vida quien murió (idea 18); null si no firmó uno.</summary>
        public WillData? Will { get; set; }

        /// <summary>Lo que recibió la fundación que eligió el testamento (idea 23).</summary>
        public decimal FoundationShare { get; set; }

        /// <summary>Si le ofreciste una parte a quien quedó fuera del testamento.</summary>
        public bool SharedWithLeftOut { get; set; }
    }
}
