namespace MistakesLife.Core.Presentation
{
    /// <summary>Una orden con precio límite que espera en la corredora, para "Lo tuyo".</summary>
    public sealed class MercadoOrderView
    {
        public MercadoOrderView(int index, string instrumentId, string icon, string title, string detail, string expires, bool buying)
        {
            Index = index;
            InstrumentId = instrumentId;
            Icon = icon;
            Title = title;
            Detail = detail;
            Expires = expires;
            Buying = buying;
        }

        /// <summary>Su lugar en la lista (para retirarla con LifePresenter.CancelStockOrder).</summary>
        public int Index { get; }

        public string InstrumentId { get; }

        /// <summary>El ícono del instrumento (código de Twemoji), o vacío.</summary>
        public string Icon { get; }

        /// <summary>"Comprar 100 acciones de Banco Nacional".</summary>
        public string Title { get; }

        /// <summary>"Si baja a $110 o menos (hoy $115)".</summary>
        public string Detail { get; }

        /// <summary>"Vence el 2 de enero de 2045 si el precio no llega".</summary>
        public string Expires { get; }

        public bool Buying { get; }
    }
}
