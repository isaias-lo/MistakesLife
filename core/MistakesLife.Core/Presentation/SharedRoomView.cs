using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu pieza" (pantallas de tu familia, boceto 5): con quién la compartes en la casa de tu familia, la casa con
    /// sus dormitorios reales y lo que puedes hacer este mes con quienes duermen contigo.
    /// </summary>
    public sealed class SharedRoomView
    {
        public SharedRoomView(IReadOnlyList<FamilyNodeView> roommates, string home, string sharedWith, IReadOnlyList<DoableActionView> actions, string ownRoom)
        {
            Roommates = roommates;
            Home = home;
            SharedWith = sharedWith;
            Actions = actions;
            OwnRoom = ownRoom;
        }

        /// <summary>Tus hermanos que duermen en tu pieza (con su punto: compiten, se toleran, aliados).</summary>
        public IReadOnlyList<FamilyNodeView> Roommates { get; }

        /// <summary>"Casa pareada de villa · 2 dormitorios · viven 6".</summary>
        public string Home { get; }

        /// <summary>"La compartes con Mateo" (o "con Mateo y Sofía").</summary>
        public string SharedWith { get; }

        /// <summary>Lo que puedes hacer este mes con ellos (las mismas acciones de Tu gente).</summary>
        public IReadOnlyList<DoableActionView> Actions { get; }

        /// <summary>Cuándo tendrías pieza propia: "Pieza solo para ti: cuando te mudes o quede una libre".</summary>
        public string OwnRoom { get; }
    }
}
