using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tus noches (D8-E2c-3, pantalla D, aprobada por Isaias el 10-12-2026): las noches de cada mes
    /// en barras, lo que te dejaron y, si salir tanto ya te pasó la cuenta, lo que dijo tu médica.
    /// </summary>
    public sealed class NightsView
    {
        /// <summary>Los últimos seis meses, del más antiguo a este.</summary>
        public IReadOnlyList<NightMonthView> Months { get; internal set; } = new List<NightMonthView>();

        /// <summary>"14 noches en seis meses".</summary>
        public string Total { get; internal set; } = string.Empty;

        /// <summary>Lo que te dejaron, de lo más nuevo a lo más viejo (hasta seis, de los últimos dos años).</summary>
        public IReadOnlyList<NightMemoryView> Memories { get; internal set; } = new List<NightMemoryView>();

        /// <summary>Lo que dijo tu médica cuando salir tanto te pasó la cuenta; vacío si no.</summary>
        public string DoctorSays { get; internal set; } = string.Empty;

        /// <summary>Tu médica: "Dra. Paula Rojas · marzo".</summary>
        public string Doctor { get; internal set; } = string.Empty;

        public int? DoctorId { get; internal set; }
    }
}
