using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Mis trámites" en la app de casas (D7b-2, bocetos aprobados por Isaias el 05-12-2026): una línea
    /// de tiempo de lo que falta para que la casa sea tuya, como el seguimiento de un pedido. Arriba
    /// cuántos pasos llevas, abajo los plazos que corren (la preaprobación vence, la promesa tiene fecha).
    /// </summary>
    public sealed class HomePaperworkView
    {
        public HomePaperworkView(string title, string priceLabel, double progress, string progressLabel, IReadOnlyList<PaperworkStepView> steps,
            IReadOnlyList<string> deadlines, string note)
        {
            Title = title;
            PriceLabel = priceLabel;
            Progress = progress;
            ProgressLabel = progressLabel;
            Steps = steps;
            Deadlines = deadlines;
            Note = note;
        }

        /// <summary>"Depto 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>"UF 2.800".</summary>
        public string PriceLabel { get; }

        /// <summary>De 0 a 1: los pasos hechos sobre el total, para la barra.</summary>
        public double Progress { get; }

        /// <summary>"Paso 3 de 7".</summary>
        public string ProgressLabel { get; }

        public IReadOnlyList<PaperworkStepView> Steps { get; }

        /// <summary>"La preaprobación del Banco Nacional vence el 12 de agosto (quedan 5 semanas)".</summary>
        public IReadOnlyList<string> Deadlines { get; }

        public string Note { get; }

        /// <summary>Lo que dice el botón para echarse atrás, con lo que pierdes si la dejas ahora.</summary>
        public string DesistLabel { get; set; } = string.Empty;
    }
}
