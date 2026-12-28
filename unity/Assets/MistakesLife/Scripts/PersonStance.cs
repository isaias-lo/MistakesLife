#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>Qué hace una persona de la escena y con qué: hacia dónde mira, la altura de su asiento y la de su mesa, en metros.</summary>
    public sealed class PersonStance
    {
        /// <summary>De pie, sin nada en especial.</summary>
        public static readonly PersonStance Standing = new PersonStance(PersonDoing.Stand);

        public PersonStance(PersonDoing doing, float seat = 0f, float table = 0f, float look = 0f)
        {
            Doing = doing;
            Seat = seat;
            Table = table;
            Look = look;
        }

        public PersonDoing Doing { get; }

        /// <summary>Altura del asiento desde el piso.</summary>
        public float Seat { get; }

        /// <summary>Altura de la mesa donde escribe.</summary>
        public float Table { get; }

        /// <summary>Cuántos grados gira la cabeza hacia lo que mira (la tele, con quien conversa).</summary>
        public float Look { get; }

        /// <summary>Si lleva casco (en una obra).</summary>
        public bool Helmet { get; set; }

        /// <summary>Si está de pie y con una mano libre: solo así usa bastón.</summary>
        public bool OnFoot => Doing == PersonDoing.Stand || Doing == PersonDoing.Talk || Doing == PersonDoing.Phone || Doing == PersonDoing.Cook || Doing == PersonDoing.Teach;
    }
}
