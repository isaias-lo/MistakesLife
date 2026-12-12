namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un momento en la hoja de la tanda (P4g-2, boceto 1A): el mes en que pasó, dónde y con quién, el
    /// texto del momento y si es el clave, que va primero (idea 5).
    /// </summary>
    public sealed class BatchMomentView
    {
        public BatchMomentView(string month, string? place, string? person, int? personId, string text, bool isKey)
        {
            Month = month;
            Place = place;
            Person = person;
            PersonId = personId;
            Text = text;
            IsKey = isKey;
        }

        /// <summary>El mes en que pasó ("marzo").</summary>
        public string Month { get; }

        /// <summary>Dónde pasó ("El trabajo"), si el momento tiene lugar.</summary>
        public string? Place { get; }

        /// <summary>Con quién ("Camila, tu pareja"), si es con alguien.</summary>
        public string? Person { get; }

        /// <summary>Quién es, para su foto carnet.</summary>
        public int? PersonId { get; }

        /// <summary>El texto del momento.</summary>
        public string Text { get; }

        /// <summary>Si es el momento clave: va primero, con su timbre.</summary>
        public bool IsKey { get; }
    }
}
