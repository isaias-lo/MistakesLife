using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La ventanita de una persona de tu casa (D16b, idea 2): quién es, qué está haciendo ahora, cómo
    /// está contigo y dos o tres cosas para hacer juntos, sin pasar por el menú.
    /// </summary>
    public sealed class HomePersonView
    {
        public HomePersonView(int id, string name, string relation, string doing, PersonMoodView? mood, IReadOnlyList<DoableActionView> actions, bool isPlayer)
        {
            Id = id;
            Name = name;
            Relation = relation;
            Doing = doing;
            Mood = mood;
            Actions = actions;
            IsPlayer = isPlayer;
        }

        public int Id { get; }

        /// <summary>Su nombre y su edad: "Rosa, 48".</summary>
        public string Name { get; }

        /// <summary>Qué es tuyo: "Mamá". Vacío si eres tú.</summary>
        public string Relation { get; }

        /// <summary>Qué hace ahora en la escena: "Está cocinando".</summary>
        public string Doing { get; }

        /// <summary>Cómo está contigo, con su motivo. Null si eres tú.</summary>
        public PersonMoodView? Mood { get; }

        /// <summary>Lo que pueden hacer juntos ahora, a lo más <see cref="LifePresenter.HomePersonActions"/>; primero lo que alcanzas a pagar.</summary>
        public IReadOnlyList<DoableActionView> Actions { get; }

        public bool IsPlayer { get; }
    }
}
