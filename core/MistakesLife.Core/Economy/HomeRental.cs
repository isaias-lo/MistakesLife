using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El arriendo de tu casa propia, del lado del dueño (D7b-3b): el aviso que publicaste en Mi Techo
    /// o Mudate, quienes te escribieron y, cuando eliges a uno, tu arrendatario con su contrato. Ver
    /// <see cref="HomeRentalRules"/>.
    /// </summary>
    public sealed class HomeRental
    {
        /// <summary>Lo que pides al mes, en dinero de los paquetes (se reajusta con el índice de precios).</summary>
        public decimal BaseRent { get; set; }

        /// <summary>Índice de precios del último reajuste: entre reajustes el arriendo no cambia.</summary>
        public double AdjustedPriceIndex { get; set; } = 1;

        /// <summary>Meses desde el último reajuste.</summary>
        public int MonthsSinceAdjustment { get; set; }

        /// <summary>Qué precio elegiste (posición en "precios": 0 el más barato).</summary>
        public int PriceStep { get; set; }

        /// <summary>Meses de garantía que pides.</summary>
        public int DepositMonths { get; set; } = 1;

        /// <summary>Si la publica un corredor (cobra comisión, revisa las deudas de los postulantes y llegan antes).</summary>
        public bool ByBroker { get; set; }

        /// <summary>Semana en que publicaste el aviso, o null si no hay aviso esperando postulantes.</summary>
        public int? ListedWeek { get; set; }

        /// <summary>Quienes te escribieron y todavía puedes elegir (ids de personaje).</summary>
        public List<int> ApplicantIds { get; } = new List<int>();

        /// <summary>Tu arrendatario (id de personaje), o null si la casa no está arrendada.</summary>
        public int? TenantId { get; set; }

        /// <summary>Desde qué semana te arrienda, o null.</summary>
        public GameDate? StartedOn { get; set; }

        /// <summary>La garantía que te dejó (a precios de ese día): se la devuelves cuando se va.</summary>
        public decimal Deposit { get; set; }

        /// <summary>La semana en que se va (le pediste la casa), o null si sigue.</summary>
        public GameDate? EndsOn { get; set; }

        /// <summary>Lo que te paga este mes, a precios del último reajuste.</summary>
        public decimal MonthlyRent => PayrollCalculator.ToToday(BaseRent, AdjustedPriceIndex);
    }
}
