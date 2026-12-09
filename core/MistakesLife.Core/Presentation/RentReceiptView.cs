namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un recibo del arriendo de tu casa (idea 2 del rediseño de Arrendarla, 07-12-2026): el papel con el mes,
    /// el monto, quién pagó y el timbre "Pagado".
    /// </summary>
    public sealed class RentReceiptView
    {
        public RentReceiptView(string title, string month, string amount, string from, string stamp)
        {
            Title = title;
            Month = month;
            Amount = amount;
            From = from;
            Stamp = stamp;
        }

        /// <summary>"RECIBO DE ARRIENDO".</summary>
        public string Title { get; }

        /// <summary>"Abril 2027".</summary>
        public string Month { get; }

        /// <summary>"$480.000".</summary>
        public string Amount { get; }

        /// <summary>"Pagó Carla · a tu cuenta".</summary>
        public string From { get; }

        /// <summary>"PAGADO".</summary>
        public string Stamp { get; }

        /// <summary>Si es el recibo de un mes que no te pagó (timbre rojo "ATRASADO", D7b-3b-2).</summary>
        public bool Late { get; set; }
    }
}
