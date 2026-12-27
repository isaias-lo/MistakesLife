using System;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La casa que es tuya (D7b-2a-3): la que compraste, con su promesa, su escritura y su inscripción
    /// (la compra entera, para verla en "Tus papeles" años después), desde cuándo tienes las llaves y si ya
    /// vives ahí o te mudas cuando termine el aviso de tu arriendo.
    /// </summary>
    public sealed class OwnedHome
    {
        public OwnedHome(HomePurchase purchase, GameDate keysDate)
        {
            Purchase = purchase ?? throw new ArgumentNullException(nameof(purchase));
            KeysDate = keysDate;
        }

        /// <summary>La compra de esta casa, con sus papeles (ya inscrita).</summary>
        public HomePurchase Purchase { get; }

        /// <summary>La semana en que el corredor te entregó las llaves.</summary>
        public GameDate KeysDate { get; }

        /// <summary>Si ya vives ahí.</summary>
        public bool LivesThere { get; set; }

        /// <summary>La semana en que te mudas (cuando termina el aviso de tu arriendo), o null si ya te mudaste o no la has fijado.</summary>
        public GameDate? MoveDate { get; set; }

        /// <summary>Desde qué semana vives ahí, o null si todavía no te mudas.</summary>
        public GameDate? MovedOn { get; set; }

        /// <summary>El arriendo de esta casa a otra persona (D7b-3b), o null si no la has publicado.</summary>
        public HomeRental? Rental { get; set; }

        /// <summary>La venta de esta casa (D7b-3c), o null si no la estás vendiendo.</summary>
        public HomeSale? Sale { get; set; }

        /// <summary>Si dejaste de pagar el dividendo: la cobranza, la demanda y el remate (D7b-3d), o null.</summary>
        public HomeForeclosure? Foreclosure { get; set; }

        /// <summary>
        /// Quien te arrendó esta casa la última vez y todavía no le dejas tu referencia (idea 8), o null.
        /// Ver <see cref="TenantReviewRules"/>.
        /// </summary>
        public int? LastTenantId { get; set; }

        /// <summary>La semana en que repactaste el crédito con el banco (idea 2), o null si nunca.</summary>
        public int? RescheduledWeek { get; set; }

        /// <summary>La semana en que pediste repactar por última vez (el banco contesta una vez al mes), o null.</summary>
        public int? RescheduleAskedWeek { get; set; }

        /// <summary>La semana en que contrataste el seguro de cesantía del crédito (idea 3), o null si no lo tienes.</summary>
        public int? InsuredSince { get; set; }

        /// <summary>La semana en que empezó la cesantía que el seguro está cubriendo, o null.</summary>
        public int? InsuranceClaimWeek { get; set; }

        /// <summary>Cuántos dividendos ya pagó el seguro por esa cesantía.</summary>
        public int InsurancePaid { get; set; }

        /// <summary>Tu pareja, si paga la cuota contigo (D7b-3d-4), o null si la pagas solo.</summary>
        public int? PartnerPaysId { get; set; }

        /// <summary>La semana en que tu pareja te dijo que no quería pagar la cuota contigo, o null.</summary>
        public int? PartnerRefusedWeek { get; set; }

        /// <summary>La vivienda ("vivienda.depto_dos_dormitorios").</summary>
        public string TypeId => Purchase.TypeId;

        /// <summary>La comuna donde está.</summary>
        public string CommuneId => Purchase.CommuneId;
    }
}
