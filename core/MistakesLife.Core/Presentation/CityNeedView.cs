namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Algo que puedes necesitar de la ciudad ("Ver a un médico"), dicho como lo que haces y no como el nombre de un
    /// lugar: así se sabe adónde ir sin aprenderse el menú (D16c-B2).
    /// </summary>
    public sealed class CityNeedView
    {
        public CityNeedView(string id, string icon, string verb, string line)
        {
            Id = id;
            Icon = icon;
            Verb = verb;
            Line = line;
        }

        /// <summary>El módulo que abre: "salud", "banco", "donde_vives", "barrio", "tramites" o "testamento".</summary>
        public string Id { get; }

        /// <summary>Su emoji.</summary>
        public string Icon { get; }

        /// <summary>"Ver a un médico".</summary>
        public string Verb { get; }

        /// <summary>Dónde o cómo está hoy: "Cesfam o consulta", "Tu hora: ...".</summary>
        public string Line { get; }

        /// <summary>Cuántas cosas te esperan ahí (una hora médica, causas abiertas).</summary>
        public int Badge { get; set; }
    }
}
