namespace MistakesLife.Core.Presentation
{
    /// <summary>Un plan ya armado con alguien de tu gente: qué, con quién y por qué ahora ("Hace 3 meses que no salen").</summary>
    public sealed class LeisurePlanView
    {
        public LeisurePlanView(int personId, string title, string reason, LeisureActivityView activity)
        {
            PersonId = personId;
            Title = title;
            Reason = reason;
            Activity = activity;
        }

        public int PersonId { get; }

        /// <summary>"Cine con Sofía".</summary>
        public string Title { get; }

        /// <summary>Un motivo real: hace cuánto no salen o que le gusta.</summary>
        public string Reason { get; }

        public LeisureActivityView Activity { get; }
    }
}
