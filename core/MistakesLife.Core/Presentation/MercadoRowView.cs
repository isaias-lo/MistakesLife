namespace MistakesLife.Core.Presentation
{
    /// <summary>Una fila de Mercado: algo que se transa, con su precio y cómo le fue en la semana.</summary>
    public sealed class MercadoRowView
    {
        public MercadoRowView(string instrumentId, string name, string ticker, string icon, string sector, string priceLabel, MercadoChangeView week, int units, string unitsLabel, bool yourJob)
        {
            InstrumentId = instrumentId;
            Name = name;
            Ticker = ticker;
            Icon = icon;
            Sector = sector;
            PriceLabel = priceLabel;
            Week = week;
            Units = units;
            UnitsLabel = unitsLabel;
            YourJob = yourJob;
        }

        public string InstrumentId { get; }

        public string Name { get; }

        /// <summary>El código corto con que se transa.</summary>
        public string Ticker { get; }

        /// <summary>Su emoji (vacío si no tiene).</summary>
        public string Icon { get; }

        /// <summary>El nombre de su rubro.</summary>
        public string Sector { get; }

        public string PriceLabel { get; }

        /// <summary>Cómo le fue en la semana.</summary>
        public MercadoChangeView Week { get; }

        /// <summary>Cuántas tienes (0 si ninguna).</summary>
        public int Units { get; }

        /// <summary>"1.200 acciones": lo que tienes, o vacío si no tienes.</summary>
        public string UnitsLabel { get; }

        /// <summary>Si es la empresa donde trabajas.</summary>
        public bool YourJob { get; }
    }
}
