namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una parte de la vida en "Qué te detiene el tiempo" (Configuración, boceto CF4): su nombre, si está encendida y
    /// cuántas veces te detuvo en el último año, para que se vea lo que cambia al apagarla.
    /// </summary>
    public sealed class StopTopicView
    {
        public StopTopicView(string id, string title, bool stops, int stoppedLastYear)
        {
            Id = id;
            Title = title;
            Stops = stops;
            StoppedLastYear = stoppedLastYear;
        }

        /// <summary>"trabajo", "plata", "salud", "amor", "familia", "estudios" o "gente".</summary>
        public string Id { get; }

        public string Title { get; }

        /// <summary>Si sus momentos de rutina te detienen (encendida) o los decide tu costumbre (apagada).</summary>
        public bool Stops { get; }

        /// <summary>Cuántos momentos de esta parte te detuvieron en el último año (los que decidiste tú).</summary>
        public int StoppedLastYear { get; }
    }
}
