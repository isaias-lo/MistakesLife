namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una salida para una estadística (idea 17, "las estadísticas son puertas"): qué puedes hacer para subirla y en
    /// qué parte del juego está, con el mismo nombre que tiene en la barra.
    /// </summary>
    public sealed class StatExitView
    {
        public StatExitView(string target, string icon, string verb, string line, string where)
        {
            Target = target;
            Icon = icon;
            Verb = verb;
            Line = line;
            Where = where;
        }

        /// <summary>Adónde lleva: "accion", "salud", "gente", "estudios" o "trabajo".</summary>
        public string Target { get; }

        /// <summary>Con <see cref="Target"/> "accion", la actividad de Tiempo libre que se abre.</summary>
        public LeisureActivityView? Activity { get; set; }

        public string Icon { get; }

        /// <summary>"Descansar".</summary>
        public string Verb { get; }

        /// <summary>"Energía +6".</summary>
        public string Line { get; }

        /// <summary>"Tiempo libre", "Ciudad", "Trabajo"...</summary>
        public string Where { get; }
    }
}
