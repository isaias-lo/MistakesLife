using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Un contrato de arriendo guardado.</summary>
    internal sealed class LeaseData
    {
        public string TypeId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        /// <summary>Arriendo en dinero de los paquetes; 0 si vino de un guardado viejo (toma el precio de la comuna).</summary>
        public decimal BaseRent { get; set; }

        public double AdjustedPriceIndex { get; set; }

        public int MonthsSinceAdjustment { get; set; }

        public int MonthsLeft { get; set; }

        public decimal Deposit { get; set; }

        /// <summary>Con quiénes comparte el arriendo (desde la versión 59; antes era uno solo, "roommateId").</summary>
        public List<int> RoommateIds { get; set; } = new List<int>();

        /// <summary>Roomies que llegaron por el aviso (desde la versión 60).</summary>
        public List<int> AdRoommateIds { get; set; } = new List<int>();

        /// <summary>Semana del aviso de "busco roomie" que espera respuestas, o null (desde la versión 60).</summary>
        public int? RoommateAdWeek { get; set; }

        /// <summary>Quienes respondieron el aviso (desde la versión 60).</summary>
        public List<int> ApplicantIds { get; set; } = new List<int>();

        /// <summary>Gastos comunes en dinero de los paquetes (desde la versión 58).</summary>
        public decimal BaseCommonFees { get; set; }

        /// <summary>Meses pagados por adelantado que quedan (desde la versión 58).</summary>
        public int PrepaidMonths { get; set; }

        /// <summary>Su aval, o null (desde la versión 58).</summary>
        public int? GuarantorId { get; set; }

        /// <summary>La semana en que avisó que se va (D7b-2a-3), o null.</summary>
        public int? NoticeWeek { get; set; }
    }
}
