namespace MistakesLife.Core.Presentation
{
    /// <summary>La oferta dentro de la llamada (D15-3e). Las opciones son las del momento pendiente.</summary>
    public sealed class CallOfferView
    {
        public CallOfferView(string said, string stamp, string salary, string contract, string start)
        {
            Said = said;
            Stamp = stamp;
            Salary = salary;
            Contract = contract;
            Start = start;
        }

        /// <summary>Lo que dice quien llama ("Te queremos ofrecer el puesto").</summary>
        public string Said { get; }

        /// <summary>El timbre: "TE OFRECEN LA PEGA" o "NUEVA OFERTA".</summary>
        public string Stamp { get; }

        /// <summary>Sueldo bruto al mes (ya con lo que subieron si pediste más).</summary>
        public string Salary { get; }

        public string Contract { get; }

        public string Start { get; }
    }
}
