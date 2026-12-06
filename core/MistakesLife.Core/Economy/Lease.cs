using System;
using System.Collections.Generic;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El contrato de arriendo que firmó el jugador: qué arrienda, dónde, cuánto
    /// paga y cuánto le queda. El arriendo de cada mes sale de aquí (no de un monto
    /// fijo del paquete): es consecuencia de lo que el jugador eligió.
    /// </summary>
    public sealed class Lease
    {
        public Lease(string typeId, string communeId, decimal baseRent, double adjustedPriceIndex, int monthsLeft, decimal deposit)
        {
            if (string.IsNullOrEmpty(typeId))
            {
                throw new ArgumentException("El contrato necesita el tipo de vivienda.", nameof(typeId));
            }

            if (baseRent < 0 || deposit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseRent), "El arriendo y la garantía no pueden ser negativos.");
            }

            TypeId = typeId;
            CommuneId = communeId ?? string.Empty;
            BaseRent = baseRent;
            AdjustedPriceIndex = adjustedPriceIndex;
            MonthsLeft = monthsLeft;
            Deposit = deposit;
        }

        /// <summary>Tipo de vivienda arrendada, por ejemplo "vivienda.pieza".</summary>
        public string TypeId { get; }

        /// <summary>Comuna donde está.</summary>
        public string CommuneId { get; }

        /// <summary>
        /// Arriendo mensual acordado, en dinero de los paquetes. 0 en un contrato
        /// que vino de un guardado viejo: toma el precio de la comuna el primer mes.
        /// </summary>
        public decimal BaseRent { get; set; }

        /// <summary>Índice de precios del último reajuste: entre reajustes el arriendo no cambia aunque haya inflación.</summary>
        public double AdjustedPriceIndex { get; set; }

        /// <summary>Meses desde el último reajuste.</summary>
        public int MonthsSinceAdjustment { get; set; }

        /// <summary>Meses que le quedan al contrato. En 0 sigue mes a mes hasta que se renueve o se deje.</summary>
        public int MonthsLeft { get; set; }

        /// <summary>Garantía que dejó al firmar (a precios de ese día); se devuelve al irse.</summary>
        public decimal Deposit { get; }

        /// <summary>
        /// Con quiénes comparte el arriendo (ids de personaje: amigos, hermanos o compañeros que se
        /// vinieron a vivir con él; hasta tres, D7a-2). Cada uno paga su parte cada mes (ver
        /// <see cref="ExpenseSystem"/> y <see cref="RoommateRules"/>).
        /// </summary>
        public List<int> RoommateIds { get; } = new List<int>();

        /// <summary>Cuáles de sus roomies llegaron por el aviso de "busco roomie" (desconocidos, D7a-2b).</summary>
        public List<int> AdRoommateIds { get; } = new List<int>();

        /// <summary>Semana en que publicó "busco roomie", o null si no tiene un aviso esperando respuestas.</summary>
        public int? RoommateAdWeek { get; set; }

        /// <summary>Quienes le escribieron por el aviso y todavía puede elegir (ids de personaje).</summary>
        public List<int> ApplicantIds { get; } = new List<int>();

        /// <summary>Ese roomie se va del contrato.</summary>
        public void RemoveRoommate(int id)
        {
            RoommateIds.Remove(id);
            AdRoommateIds.Remove(id);
        }

        /// <summary>Se van todos los roomies.</summary>
        public void ClearRoommates()
        {
            RoommateIds.Clear();
            AdRoommateIds.Clear();
        }

        /// <summary>
        /// Gastos comunes al mes que se pagan aparte del arriendo (deptos y condominios), en dinero de
        /// los paquetes (D7a). Suben con la inflación, como los demás precios.
        /// </summary>
        public decimal BaseCommonFees { get; set; }

        /// <summary>
        /// Meses ya pagados por adelantado al firmar (D7a): esos meses no se cobra el arriendo.
        /// </summary>
        public int PrepaidMonths { get; set; }

        /// <summary>
        /// La semana en que le avisó al arrendador que se va (D7b-2a-3), o null si no ha avisado. El
        /// contrato pide avisar con unos meses; si se va antes de que se cumplan, paga los que faltan.
        /// </summary>
        public Time.GameDate? NoticeGivenOn { get; set; }

        /// <summary>Quién es su aval (id de personaje), o null si arrendó sin aval (D7a).</summary>
        public int? GuarantorId { get; set; }

        /// <summary>Pone los roomies de un guardado (para leer partidas).</summary>
        internal Lease WithRoommates(IEnumerable<int>? ids, IEnumerable<int>? fromAd = null, IEnumerable<int>? applicants = null)
        {
            RoommateIds.AddRange(ids ?? Array.Empty<int>());
            AdRoommateIds.AddRange(fromAd ?? Array.Empty<int>());
            ApplicantIds.AddRange(applicants ?? Array.Empty<int>());
            return this;
        }

        /// <summary>Lo que se paga este mes, a precios del último reajuste.</summary>
        public decimal MonthlyRent => PayrollCalculator.ToToday(BaseRent, AdjustedPriceIndex);
    }
}
