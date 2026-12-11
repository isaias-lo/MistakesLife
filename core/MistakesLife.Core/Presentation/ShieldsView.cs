using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tus escudos (D8-E2c, pantalla G, en Tu dinero): los dos seguros que existen de verdad con su
    /// precio al mes, tus cuidados (gratis) y el recibo del año (idea 53): cuánto pagas al año y
    /// cuánto te salvaron este año.
    /// </summary>
    public sealed class ShieldsView
    {
        public IReadOnlyList<ShieldView> Shields { get; internal set; } = new List<ShieldView>();

        /// <summary>Tus cuidados, cada uno ✓ o ✕.</summary>
        public IReadOnlyList<CareChipView> Cares { get; internal set; } = new List<CareChipView>();

        /// <summary>El año del recibo ("2027").</summary>
        public string Year { get; internal set; } = string.Empty;

        /// <summary>Lo que pagas al año por los seguros que tienes ("$163.080").</summary>
        public string YearCost { get; internal set; } = string.Empty;

        /// <summary>Lo que te salvaron este año ("$189.990", o "$0").</summary>
        public string Saved { get; internal set; } = string.Empty;

        /// <summary>El timbre del recibo ("Valió la pena", "Este año no lo usaste"), o vacío si no tienes seguros.</summary>
        public string Stamp { get; internal set; } = string.Empty;

        /// <summary>Si el timbre es bueno (te salvó más de lo que pagas).</summary>
        public bool StampGood { get; internal set; }
    }
}
