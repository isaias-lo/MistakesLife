using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Trabajo cuando no tienes pega (D15-3g, opción B "la vitrina de la app", aprobada por Isaias
    /// el 02-12-2026): cuánto llevas buscando en grande, tus números de verdad, lo último que pasó
    /// y lo que puedes pedir (empezar a buscar, cambiar cómo buscas). Los avisos para ti salen de
    /// <see cref="LifePresenter.JobPortal"/>.
    /// </summary>
    public sealed class JobSearchPageView
    {
        public JobSearchPageView(bool searching, string weeks, string numbers, string? method, JournalLine? latest, IReadOnlyList<ActionView> actions)
        {
            Searching = searching;
            Weeks = weeks;
            Numbers = numbers;
            Method = method;
            Latest = latest;
            Actions = actions;
        }

        /// <summary>Si estás buscando pega (con la marca de búsqueda); si no, la página ofrece empezar.</summary>
        public bool Searching { get; }

        /// <summary>Cuánto llevas buscando ("7 semanas", "Desde esta semana"); si no buscas, "No estás buscando".</summary>
        public string Weeks { get; }

        /// <summary>Tus números en una línea ("Postulaciones: 14 · llamadas: 3 · entrevistas: 1"); vacío si no buscas.</summary>
        public string Numbers { get; }

        /// <summary>Cómo buscas ("Por portales de empleo"); null si todavía no lo decides.</summary>
        public string? Method { get; }

        /// <summary>Lo último de tu búsqueda que quedó en el diario (te llamaron, te descartaron...); null si nada.</summary>
        public JournalLine? Latest { get; }

        /// <summary>Lo que puedes pedir aquí: empezar a buscar o cambiar cómo buscas (momentos a pedido "accion.busqueda.").</summary>
        public IReadOnlyList<ActionView> Actions { get; }
    }
}
