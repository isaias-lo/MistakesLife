using System.Collections.Generic;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cómo se reparte una herencia (con o sin testamento): cuánto recibe cada persona por su id y cuánto la
    /// fundación elegida. Ver <see cref="WillRules.Distribute"/>.
    /// </summary>
    public sealed class WillDistribution
    {
        /// <summary>Lo que recibe cada persona (herederos por ley y quien eligió el testamento).</summary>
        public Dictionary<int, decimal> People { get; } = new Dictionary<int, decimal>();

        /// <summary>La fundación que recibe la libre disposición (id del paquete), o vacío.</summary>
        public string Foundation { get; set; } = string.Empty;

        /// <summary>Lo que recibe la fundación.</summary>
        public decimal ToFoundation { get; set; }

        /// <summary>Lo que recibe esa persona (0 si nada).</summary>
        public decimal Of(int personId) => People.TryGetValue(personId, out decimal amount) ? amount : 0;
    }
}
