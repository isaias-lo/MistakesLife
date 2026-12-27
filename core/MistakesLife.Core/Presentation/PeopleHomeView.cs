using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu gente en una sola pantalla (D16c, bocetos aprobados por Isaias el 27-12-2026): las caras de arriba,
    /// quién te necesita, adónde salir y tu familia. Al tocar a alguien se abre su ventanita
    /// (<see cref="LifePresenter.PersonSheet"/>). Se arma con <see cref="LifePresenter.PeopleHome"/>.
    /// </summary>
    public sealed class PeopleHomeView
    {
        public PeopleHomeView(FreeTimeView? freeTime, IReadOnlyList<PeopleFaceView> faces, PersonNeedView? need, IReadOnlyList<OutingOfferView> outings, IReadOnlyList<PersonRowView> family, int everyone)
        {
            FreeTime = freeTime;
            Faces = faces;
            Need = need;
            Outings = outings;
            Family = family;
            Everyone = everyone;
        }

        /// <summary>El tiempo libre que te queda este mes; null si todavía no tienes horario.</summary>
        public FreeTimeView? FreeTime { get; }

        /// <summary>Las caras de arriba, a lo más <see cref="LifePresenter.MaxFaces"/>: primero quien tiene algo nuevo.</summary>
        public IReadOnlyList<PeopleFaceView> Faces { get; }

        /// <summary>La persona que más te necesita ahora; null si no hay nadie con quien hacer algo.</summary>
        public PersonNeedView? Need { get; }

        /// <summary>Adónde salir con alguien, a lo más <see cref="LifePresenter.MaxOutings"/> lugares; cambian con el mes.</summary>
        public IReadOnlyList<OutingOfferView> Outings { get; }

        /// <summary>Tu familia viva, en el orden de siempre (papás, pareja, hijos, hermanos, abuelos).</summary>
        public IReadOnlyList<PersonRowView> Family { get; }

        /// <summary>Cuántas personas hay en total en tu gente (cercanos y conocidos).</summary>
        public int Everyone { get; }
    }
}
