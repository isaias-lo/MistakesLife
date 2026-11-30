namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un rubro del portal de empleo (D15-3d): una carrera, un oficio o los puestos generales,
    /// con su ícono y cuántos avisos tiene esta semana. Sirve para filtrar los avisos.
    /// </summary>
    public sealed class JobRubroView
    {
        public JobRubroView(string id, string icon, string name, int count, bool yours)
        {
            Id = id;
            Icon = icon;
            Name = name;
            Count = count;
            Yours = yours;
        }

        /// <summary>El id de la carrera o el oficio, o "general".</summary>
        public string Id { get; }

        public string Icon { get; }

        /// <summary>El nombre corto del rubro en tu país ("Software" en Chile, "Sistemas" en Argentina).</summary>
        public string Name { get; }

        /// <summary>Cuántos avisos de este rubro hay esta semana.</summary>
        public int Count { get; }

        /// <summary>Es el rubro de tu carrera o de tu pega.</summary>
        public bool Yours { get; }
    }
}
