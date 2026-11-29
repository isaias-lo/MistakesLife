namespace MistakesLife.Core.Presentation
{
    /// <summary>La foto de un capítulo: el día del momento que le dio el título, dónde y con quién.</summary>
    public sealed class ChapterPhotoView
    {
        public ChapterPhotoView(string when, string? place, string? person, int? personId, string? placeKey = null)
        {
            When = when;
            Place = place;
            Person = person;
            PersonId = personId;
            PlaceKey = placeKey;
        }

        /// <summary>El día ("14 de mayo").</summary>
        public string When { get; }

        /// <summary>Dónde ("Tu casa"), si se sabe.</summary>
        public string? Place { get; }

        /// <summary>Con quién (su nombre), si había alguien.</summary>
        public string? Person { get; }

        /// <summary>Id de esa persona, para dibujar su retrato; null si no había nadie.</summary>
        public int? PersonId { get; }

        /// <summary>La clave del lugar de ese momento (`lugar.plaza`), para armar su escena; null si no se sabe.</summary>
        public string? PlaceKey { get; }
    }
}
