namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una decisión que tomó la costumbre (P4a, Vida ágil), para "Lo que hiciste por costumbre" en el
    /// capítulo del año: el mes, lo que hiciste y por qué lo hizo así la costumbre.
    /// </summary>
    public sealed class HabitLineView
    {
        public HabitLineView(string month, string choice, bool asLastTime, string reason, int? personId = null)
        {
            PersonId = personId;
            Month = month;
            Choice = choice;
            AsLastTime = asLastTime;
            Reason = reason;
        }

        /// <summary>El mes ("marzo").</summary>
        public string Month { get; }

        /// <summary>Lo que hiciste: el texto de la opción ("Cambiarle un domingo a alguien del equipo").</summary>
        public string Choice { get; }

        /// <summary>Si repitió lo que tú elegiste la última vez; si no, salió de tu forma de ser.</summary>
        public bool AsLastTime { get; }

        /// <summary>El porqué en palabras ("Como la última vez" o "Por cómo eres").</summary>
        public string Reason { get; }

        /// <summary>Con quién fue (para su foto carnet); si fue sin nadie, tú mismo.</summary>
        public int? PersonId { get; }

        /// <summary>
        /// El rasgo que pesó cuando salió de cómo eres (idea 40): "te cuesta decir que no". Vacío si
        /// repitió lo tuyo o si ningún rasgo pesó.
        /// </summary>
        public string Trait { get; set; } = string.Empty;
    }
}
