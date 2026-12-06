namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una forma de conseguir una ayuda técnica (D8-3b parte 3, idea 16 "pagar o esperar"): nueva,
    /// usada o con la ayuda del Estado.
    /// </summary>
    public sealed class DisabilityAidWayView
    {
        public DisabilityAidWayView(string way, string title, string detail, string price, bool enabled, string disabledNote)
        {
            Way = way;
            Title = title;
            Detail = detail;
            Price = price;
            Enabled = enabled;
            DisabledNote = disabledNote;
        }

        /// <summary>"nueva", "usada" o "estado" (ver <see cref="Health.DisabilityAid"/>).</summary>
        public string Way { get; }

        public string Title { get; }

        public string Detail { get; }

        /// <summary>"$110.000" o "$0 si te aprueban".</summary>
        public string Price { get; }

        public bool Enabled { get; }

        /// <summary>Por qué no se puede ahora ("No te alcanza"), o vacío.</summary>
        public string DisabledNote { get; }
    }
}
