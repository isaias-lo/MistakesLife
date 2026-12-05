namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que tienes en la bolsa: cuántas, cuánto valen hoy y cuánto ganas o pierdes.</summary>
    public sealed class MercadoHoldingView
    {
        public MercadoHoldingView(MercadoRowView row, string unitsLabel, string valueLabel, string costLabel, string gainLabel, MercadoChangeView gain)
        {
            Row = row;
            UnitsLabel = unitsLabel;
            ValueLabel = valueLabel;
            CostLabel = costLabel;
            GainLabel = gainLabel;
            Gain = gain;
        }

        public MercadoRowView Row { get; }

        /// <summary>"1.000 acciones".</summary>
        public string UnitsLabel { get; }

        /// <summary>Lo que valen hoy.</summary>
        public string ValueLabel { get; }

        /// <summary>Lo que te costaron, con comisiones.</summary>
        public string CostLabel { get; }

        /// <summary>La plata que ganas o pierdes ("+$12.300" o "−$4.100").</summary>
        public string GainLabel { get; }

        /// <summary>Lo mismo como porcentaje de lo que te costaron.</summary>
        public MercadoChangeView Gain { get; }
    }
}
