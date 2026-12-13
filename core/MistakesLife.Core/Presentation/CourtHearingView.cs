using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La audiencia del juicio con el banco (D8-E2c-2, bocetos aprobados por Isaias el 10-12-2026):
    /// quien juzga con su cara y lo que te pregunta, la causa, lo que se juega, "Tus pruebas"
    /// (idea 51: lo que hiciste bien y mal, con ✓ o ×) y las formas de defenderte como cajas.
    /// </summary>
    public sealed class CourtHearingView
    {
        /// <summary>Quien juzga (para su foto carnet); null en una partida vieja sin jueza ni juez.</summary>
        public int? JudgeId { get; internal set; }

        /// <summary>"Jueza Paula Rojas".</summary>
        public string Judge { get; internal set; } = string.Empty;

        /// <summary>Lo que te dice al empezar, entre comillas.</summary>
        public string JudgeSays { get; internal set; } = string.Empty;

        /// <summary>"Juzgado de Policía Local · Rol R-12-2027".</summary>
        public string Court { get; internal set; } = string.Empty;

        /// <summary>Lo que se juega: el resto que el banco no te devolvió.</summary>
        public string AtStake { get; internal set; } = string.Empty;

        /// <summary>Tus pruebas: cada cuidado con si lo tenías.</summary>
        public IReadOnlyList<CareChipView> Evidence { get; internal set; } = new List<CareChipView>();

        /// <summary>Las formas de defenderte.</summary>
        public IReadOnlyList<CourtOptionView> Options { get; internal set; } = new List<CourtOptionView>();
    }
}
