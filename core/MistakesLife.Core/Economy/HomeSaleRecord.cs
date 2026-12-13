using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La última casa que vendiste (D7b-3c): su liquidación en papel (precio, lo que se pagó al banco, el
    /// prepago, el corredor, los gastos, el impuesto y lo que llegó a tu cuenta) y la casa para su última foto.
    /// Montos en pesos del día de la venta.
    /// </summary>
    public sealed class HomeSaleRecord
    {
        public string CountryId { get; set; } = string.Empty;

        public string TypeId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        public GameDate SoldOn { get; set; }

        /// <summary>A quién se la vendiste (id de personaje).</summary>
        public int BuyerId { get; set; }

        /// <summary>El precio, en la unidad del país.</summary>
        public decimal Units { get; set; }

        /// <summary>Lo que pagaste por ella, en la unidad del país.</summary>
        public decimal BoughtUnits { get; set; }

        /// <summary>El precio en pesos de ese día.</summary>
        public decimal Price { get; set; }

        /// <summary>Lo que se pagó al banco para alzar la hipoteca.</summary>
        public decimal Mortgage { get; set; }

        /// <summary>El interés extra por pagar el crédito antes (prepago).</summary>
        public decimal Prepayment { get; set; }

        /// <summary>La comisión del corredor con su IVA.</summary>
        public decimal Broker { get; set; }

        /// <summary>Otros gastos de quien vende (Sellos, certificados).</summary>
        public decimal Costs { get; set; }

        /// <summary>El impuesto a la ganancia.</summary>
        public decimal Tax { get; set; }

        /// <summary>Lo que llegó a tu cuenta (puede ser negativo si debías más de lo que valía).</summary>
        public decimal Net { get; set; }

        /// <summary>Si vivías ahí cuando la entregaste.</summary>
        public bool LivedThere { get; set; }

        /// <summary>Lo que ganaste sobre lo que pagaste, en la unidad del país (negativo si perdiste).</summary>
        public decimal GainUnits => Units - BoughtUnits;
    }
}
