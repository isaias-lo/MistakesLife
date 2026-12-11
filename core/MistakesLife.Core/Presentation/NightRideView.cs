using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una forma de volver en la pantalla "¿Cómo vuelves?" (D8-E2c): su caja para comparar.</summary>
    public sealed class NightRideView
    {
        public NightRideView(int position, string name, string icon, string price, IReadOnlyList<string> pros, IReadOnlyList<string> cons)
        {
            Position = position;
            Name = name;
            Icon = icon;
            Price = price;
            Pros = pros;
            Cons = cons;
        }

        /// <summary>Su posición en las opciones del momento: se elige con ella.</summary>
        public int Position { get; }

        /// <summary>"Cabify hasta la casa".</summary>
        public string Name { get; }

        /// <summary>El dibujo de la caja (un emoji), o vacío.</summary>
        public string Icon { get; }

        /// <summary>Lo que cuesta hoy ("$3.700", "$0").</summary>
        public string Price { get; }

        /// <summary>Lo que baja el riesgo (timbre ✓).</summary>
        public IReadOnlyList<string> Pros { get; }

        /// <summary>Lo que lo sube (timbre ▲).</summary>
        public IReadOnlyList<string> Cons { get; }
    }
}
