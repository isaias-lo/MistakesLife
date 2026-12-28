#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>Un puesto: dónde van los pies, hacia dónde mira y qué hace.</summary>
    public sealed class WorkSpot
    {
        public WorkSpot(Vector3 feet, float turn, PersonStance stance)
        {
            Feet = feet;
            Turn = turn;
            Stance = stance;
        }

        public Vector3 Feet { get; }

        public float Turn { get; }

        public PersonStance Stance { get; }
    }
}
