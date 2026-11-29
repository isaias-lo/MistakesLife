namespace MistakesLife.Core.Presentation
{
    /// <summary>Una salida cuando no te arriendan solo (D7a-3): un aval, un roomie o buscar avisos del dueño.</summary>
    public sealed class HousingOutView
    {
        public HousingOutView(string kind, int? personId, string title, string message)
        {
            Kind = kind;
            PersonId = personId;
            Title = title;
            Message = message;
        }

        /// <summary>"aval", "roomie" o "dueno".</summary>
        public string Kind { get; }

        /// <summary>Quién sería tu aval, o null.</summary>
        public int? PersonId { get; }

        /// <summary>"Pedirle a tu mamá que sea tu aval".</summary>
        public string Title { get; }

        /// <summary>"Su hogar gana $1.253.610 y te quiere: probablemente acepte. Si no pagas, le cobran a ella."</summary>
        public string Message { get; }
    }
}
