using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>La liquidación del remate de tu casa (D7b-3d), para el papel con timbre REMATADA.</summary>
    public sealed class HomeForeclosureRecord
    {
        public string CountryId { get; set; } = string.Empty;

        /// <summary>La vivienda que se remató.</summary>
        public string TypeId { get; set; } = string.Empty;

        public string CommuneId { get; set; } = string.Empty;

        /// <summary>La semana del remate.</summary>
        public GameDate AuctionedOn { get; set; }

        /// <summary>En cuánto se la adjudicaron.</summary>
        public decimal Price { get; set; }

        /// <summary>Si nadie ofreció y el banco se quedó con ella por el mínimo.</summary>
        public bool ToBank { get; set; }

        /// <summary>Lo que le debías al banco por el crédito.</summary>
        public decimal Mortgage { get; set; }

        /// <summary>El interés por mora.</summary>
        public decimal Penalty { get; set; }

        /// <summary>Las costas del juicio.</summary>
        public decimal Costs { get; set; }

        /// <summary>Lo que sobró y llegó a tu cuenta (0 si no sobró).</summary>
        public decimal Surplus { get; set; }

        /// <summary>Lo que quedaste debiendo porque el remate no alcanzó (0 si alcanzó).</summary>
        public decimal Leftover { get; set; }

        /// <summary>Lo que valía la casa ese mes (para decir cuánto perdiste frente a venderla tú).</summary>
        public decimal Value { get; set; }

        /// <summary>Si vivías ahí.</summary>
        public bool LivedThere { get; set; }
    }
}
