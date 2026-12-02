using System.Collections.Generic;
using MistakesLife.Core.Devices;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Flechazo, la app de citas del celular: los perfiles que quedan por mirar esta semana, tus
    /// matches con su conversación y a quién quieres ver.
    /// </summary>
    public sealed class FlechazoView
    {
        public FlechazoView(IReadOnlyList<FlechazoProfileView> profiles, string leftLabel, IReadOnlyList<FlechazoMatchView> matches, int unseen,
            FlechazoShow show, int minAge, int maxAge, IReadOnlyList<FlechazoPlaceView> places, string partnerNote)
        {
            Profiles = profiles;
            LeftLabel = leftLabel;
            Matches = matches;
            Unseen = unseen;
            Show = show;
            MinAge = minAge;
            MaxAge = maxAge;
            Places = places;
            PartnerNote = partnerNote;
        }

        /// <summary>Los perfiles que quedan por mirar esta semana, en orden (el primero es el que se muestra).</summary>
        public IReadOnlyList<FlechazoProfileView> Profiles { get; }

        /// <summary>"Quedan 7 perfiles esta semana", o que vuelven la semana que viene.</summary>
        public string LeftLabel { get; }

        /// <summary>Tus matches, el más nuevo primero.</summary>
        public IReadOnlyList<FlechazoMatchView> Matches { get; }

        /// <summary>Matches con algo nuevo que no has visto.</summary>
        public int Unseen { get; }

        /// <summary>A quién quieres ver.</summary>
        public FlechazoShow Show { get; }

        public int MinAge { get; }

        public int MaxAge { get; }

        /// <summary>Los lugares a los que puedes invitar a una primera cita.</summary>
        public IReadOnlyList<FlechazoPlaceView> Places { get; }

        /// <summary>Si tienes pareja, un aviso ("Estás saliendo con Camila"); si no, vacío.</summary>
        public string PartnerNote { get; }

        /// <summary>La edad más baja que se puede elegir.</summary>
        public const int YoungestAge = FlechazoRules.MinAge;

        /// <summary>La edad más alta que se puede elegir.</summary>
        public const int OldestAge = 80;
    }
}
