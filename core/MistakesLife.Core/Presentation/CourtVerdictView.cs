using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La sentencia del juicio con el banco (D8-E2c-2, idea 52): un papel con el rol y el mes, por
    /// qué se decidió así, lo que pasa con tu plata y tu crédito, la firma de quien juzga y el
    /// timbre grande "Ganaste" o "Perdiste".
    /// </summary>
    public sealed class CourtVerdictView
    {
        /// <summary>"Rol R-12-2027 · junio".</summary>
        public string Heading { get; internal set; } = string.Empty;

        /// <summary>Por qué se decidió así (el texto de la opción que queda).</summary>
        public string Reason { get; internal set; } = string.Empty;

        /// <summary>Lo que pasa con tu plata y con el crédito.</summary>
        public IReadOnlyList<CourtLineView> Lines { get; internal set; } = new List<CourtLineView>();

        /// <summary>Si ganaste.</summary>
        public bool Won { get; internal set; }

        /// <summary>El timbre: "Ganaste" o "Perdiste".</summary>
        public string Stamp { get; internal set; } = string.Empty;

        /// <summary>La firma, a mano: "Paula Rojas".</summary>
        public string Signature { get; internal set; } = string.Empty;

        /// <summary>Bajo la firma: "Jueza" o "Juez".</summary>
        public string SignatureRole { get; internal set; } = string.Empty;

        /// <summary>Su lugar entre las opciones del momento (la única que queda).</summary>
        public int Position { get; internal set; }
    }
}
