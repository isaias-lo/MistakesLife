namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un botón de la barra de abajo (D16c-B2, aprobado por Isaias el 27-12-2026). La barra crece con la edad: un botón
    /// que todavía no sirve no aparece apagado, simplemente no está.
    /// </summary>
    public sealed class BarButtonView
    {
        public const string People = "gente";
        public const string Daily = "diario";
        public const string FreeTime = "tiempo";
        public const string Money = "dinero";
        public const string City = "ciudad";
        public const string Health = "salud";

        public BarButtonView(string id, string label)
        {
            Id = id;
            Label = label;
        }

        public string Id { get; }

        /// <summary>"Tu gente", "Colegio", "Tiempo libre"...</summary>
        public string Label { get; }

        /// <summary>Si algo te espera ahí (una hora médica, una deuda, un ramo en rojo).</summary>
        public bool Waiting { get; set; }

        /// <summary>Solo en Tiempo libre: cuántos te quedan este mes.</summary>
        public int? Count { get; set; }
    }
}
