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

        /// <summary>
        /// En qué mes del contrato deja de pagar (contando desde 1), o null si paga siempre. Se decide al
        /// firmar, de la semilla (ver <see cref="RentTroubleRules.StopsPayingMonth"/>); un acuerdo en cuotas
        /// lo vuelve a null.
        /// </summary>
        public int? StopsPayingMonth { get; set; }

        /// <summary>Meses del contrato que ya pasaron cobrándole (el mes de la firma es el 1).</summary>
        public int MonthsIn { get; set; } = 1;

        /// <summary>En qué va el cobro si no paga.</summary>
        public RentTroubleStage Trouble { get; set; }

        /// <summary>Cuántos meses de arriendo te debe.</summary>
        public int MonthsOwed { get; set; }

        /// <summary>Lo que te debe, en pesos de cada mes que no pagó.</summary>
        public decimal Owed { get; set; }

        /// <summary>Si ya le ofreciste pagar en cuotas (se ofrece una vez).</summary>
        public bool InstallmentsOffered { get; set; }

        /// <summary>La cuota que paga cada mes además del arriendo, si aceptó pagar en cuotas.</summary>
        public decimal Installment { get; set; }

        /// <summary>Cuántas cuotas le quedan.</summary>
        public int InstallmentsLeft { get; set; }

        /// <summary>La semana en que lo demandaste, o null.</summary>
        public GameDate? SuedOn { get; set; }

        /// <summary>La semana del lanzamiento (te devuelven la casa), o null si no hay juicio.</summary>
        public GameDate? EvictionOn { get; set; }

        /// <summary>Si pediste la restitución anticipada (Chile, Ley 21.461).</summary>
        public bool EarlyRestitution { get; set; }

        /// <summary>
        /// El precio al mes del aviso falso que copió tus fotos (idea 10), a precios del aviso; 0 si nadie
        /// copió tu aviso. Ver <see cref="CopiedListingRules"/>.
        /// </summary>
        public decimal CopiedRent { get; set; }

        /// <summary>Quien cayó con el aviso falso y te escribió (id de personaje), o null.</summary>
        public int? CopyVictimId { get; set; }

        /// <summary>Si avisaste a la app y bajaron el aviso falso.</summary>
        public bool CopyReported { get; set; }

        /// <summary>Si pusiste la denuncia por el aviso copiado (la marca queda en tus denuncias).</summary>
        public bool CopyFiled { get; set; }

        /// <summary>
        /// El índice de precios en que tu arrendatario te pidió dejar el reajuste (a la mitad, idea 13), o 0
        /// si no pidió nada. Se responde ese mes; si no respondes, queda el reajuste completo.
        /// </summary>
        public double AdjustAskIndex { get; set; }

        /// <summary>El índice de precios antes del último reajuste (para mostrar de cuánto a cuánto subió).</summary>
        public double AdjustFromIndex { get; set; }

        /// <summary>Lo que te paga este mes, a precios del último reajuste.</summary>
        public decimal MonthlyRent => PayrollCalculator.ToToday(BaseRent, AdjustedPriceIndex);
    }
}
