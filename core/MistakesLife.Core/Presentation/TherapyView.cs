using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu terapia" en Salud (D8-4b, boceto E): con quién vas, cuánto has avanzado, tu ánimo mes a mes
    /// (idea 72), lo que hoy te pesa o te ayuda (ideas 73 y 78), lo que aprendiste (idea 74) y dónde pedir
    /// ayuda. Si tu médica te derivó y todavía no eliges, <see cref="Referred"/> y no hay terapia.
    /// </summary>
    public sealed class TherapyView
    {
        public string Title { get; set; } = string.Empty;

        /// <summary>El modelo de la consulta de la psicóloga por dentro, para la foto: "salida.psicologa".</summary>
        public string RoomModel { get; set; } = string.Empty;

        /// <summary>Lo que dice arriba si todavía no eliges: "Son personas, cada una con su forma...".</summary>
        public string Lead { get; set; } = string.Empty;

        /// <summary>La línea de la fila en la entrada de Salud: "Con Camila Soto · vas en 40 de 100".</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Tu médica te derivó y todavía no eliges a tu psicóloga.</summary>
        public bool Referred { get; set; }

        /// <summary>Si la terapia sigue.</summary>
        public bool Active { get; set; }

        /// <summary>La psicóloga, o null si todavía no eliges.</summary>
        public int? TherapistId { get; set; }

        public string TherapistName { get; set; } = string.Empty;

        /// <summary>"Cesfam · GES · $2.440 al mes".</summary>
        public string TherapistLine { get; set; } = string.Empty;

        /// <summary>De 0 a 100 (100 es el alta).</summary>
        public int Progress { get; set; }

        /// <summary>"Vas en 40 de 100 · 8 sesiones".</summary>
        public string ProgressLabel { get; set; } = string.Empty;

        /// <summary>"ALTA" o "LA DEJASTE" si terminó; vacío si sigue.</summary>
        public string Stamp { get; set; } = string.Empty;

        /// <summary>Si el timbre es de algo malo (la dejaste).</summary>
        public bool StampBad { get; set; }

        public string MonthsTitle { get; set; } = string.Empty;

        public IReadOnlyList<TherapyMonthView> Months { get; set; } = new List<TherapyMonthView>();

        /// <summary>"Lo que anotó Camila": una frase según cuánto avanzaste.</summary>
        public string NoteTitle { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        public string CausesTitle { get; set; } = string.Empty;

        /// <summary>Lo que hoy te pesa (▲) y lo que te ayuda (✓), con palabras.</summary>
        public IReadOnlyList<ConsultCauseView> Causes { get; set; } = new List<ConsultCauseView>();

        public string LearnedTitle { get; set; } = string.Empty;

        /// <summary>Lo que aprendiste en tus terapias (idea 74): "Pones límites en la pega".</summary>
        public IReadOnlyList<string> Learned { get; set; } = new List<string>();

        /// <summary>Dónde pedir ayuda, siempre visible.</summary>
        public string Help { get; set; } = string.Empty;

        /// <summary>Si hay otra psicóloga a la que te puedes cambiar (idea 76).</summary>
        public bool CanChange { get; set; }

        public bool CanQuit { get; set; }

        /// <summary>Lo que pasa si la dejas: "Si la dejas a medias, la depresión puede volver".</summary>
        public string QuitNote { get; set; } = string.Empty;
    }
}
