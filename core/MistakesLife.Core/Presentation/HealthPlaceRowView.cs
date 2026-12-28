namespace MistakesLife.Core.Presentation
{
    /// <summary>Un lugar donde atenderse en la entrada de Salud (boceto C de D8-1): su foto, nombre y lo que cuesta.</summary>
    public sealed class HealthPlaceRowView
    {
        public HealthPlaceRowView(string id, string name, string shape, string line, bool canUse, string price = "", string wait = "")
        {
            Price = price;
            Wait = wait;
            Id = id;
            Name = name;
            Shape = shape;
            Line = line;
            CanUse = canUse;
        }

        /// <summary>Id del lugar: se pasa a <see cref="LifePresenter.OpenHealthPlace"/>.</summary>
        public string Id { get; }

        /// <summary>"Cesfam", "Consulta particular".</summary>
        public string Name { get; }

        /// <summary>El modelo 3D del lugar (la foto): "cesfam", "consulta".</summary>
        public string Shape { get; }

        /// <summary>"Gratis · hora en 2 semanas", "$4.560 con bono · esta semana".</summary>
        public string Line { get; }

        /// <summary>Solo lo que cuesta ("Gratis", "Desde $7.464"), para ponerlo a la derecha; vacío si no puede ir.</summary>
        public string Price { get; }

        /// <summary>Solo la espera ("Hora para la próxima semana"); vacío si no puede ir.</summary>
        public string Wait { get; }

        /// <summary>Si su previsión le deja atenderse ahí (al Cesfam va solo quien está en Fonasa).</summary>
        public bool CanUse { get; }
    }
}
