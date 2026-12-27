using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ventanita de una persona de Tu gente (D16c): su ficha, cómo está contigo, lo último que vivieron con su
    /// foto y todo lo que pueden hacer juntos: lo de su ficha y las salidas del barrio con ella.
    /// </summary>
    public sealed class PersonSheetView
    {
        public PersonSheetView(PersonCardView card, PersonMoodView? mood, LivedView? last, YearPhotoView? lastPhoto, IReadOnlyList<DoableActionView> actions)
        {
            Card = card;
            Mood = mood;
            Last = last;
            LastPhoto = lastPhoto;
            Actions = actions;
        }

        /// <summary>Su ficha de siempre (quién es, lo vivido, lo que le puedes pedir).</summary>
        public PersonCardView Card { get; }

        /// <summary>Cómo está contigo; null si murió.</summary>
        public PersonMoodView? Mood { get; }

        /// <summary>Lo último que vivieron; null si todavía nada.</summary>
        public LivedView? Last { get; }

        /// <summary>Dónde fue lo último que vivieron, en 3D; null si ese momento no tiene un lugar que mostrar.</summary>
        public YearPhotoView? LastPhoto { get; }

        /// <summary>Lo que pueden hacer juntos: primero lo que te alcanza.</summary>
        public IReadOnlyList<DoableActionView> Actions { get; }
    }
}
