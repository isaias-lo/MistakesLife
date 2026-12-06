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

        /// <summary>Lo que dice el botón para echarse atrás, con lo que pierdes si la dejas ahora; vacío después de firmar.</summary>
        public string DesistLabel { get; set; } = string.Empty;

        /// <summary>
        /// "Plata para la firma" (D7b-2a-2, idea 5 del tablero): el pie que falta y cada gasto por su nombre
        /// ("Impuesto de timbres" y "UF 17,9"). Vacía antes de que los papeles estén listos y después de firmar.
        /// </summary>
        public IReadOnlyList<HomeSaleLineView> MoneyLines { get; set; } = new List<HomeSaleLineView>();

        /// <summary>"Necesitas UF 311,5 · $12.150.000".</summary>
        public string MoneyTotal { get; set; } = string.Empty;

        /// <summary>"Tienes $11.000.000 en tu cuenta y en la meta del pie".</summary>
        public string MoneyHave { get; set; } = string.Empty;

        /// <summary>"Te faltan $1.150.000" o "Te alcanza".</summary>
        public string MoneyGap { get; set; } = string.Empty;

        /// <summary>Si le falta plata para la firma (la palabra va siempre con el color).</summary>
        public bool MoneyShort { get; set; }

        /// <summary>De 0 a 1: cuánto de lo que necesita ya tiene, para la barra.</summary>
        public double MoneyProgress { get; set; }

        /// <summary>
        /// Lo que vas a firmar, para leer antes (idea 2 del tablero): el precio y tu nombre, el crédito con
        /// sus años y su tasa, los seguros que suben el dividendo. Vacía si todavía no hay día de firma.
        /// </summary>
        public IReadOnlyList<string> Reading { get; set; } = new List<string>();

        /// <summary>"Tus papeles" (idea 7): la promesa, la escritura y la inscripción, con su fecha o su foja.</summary>
        public IReadOnlyList<HomeSaleLineView> Papers { get; set; } = new List<HomeSaleLineView>();

        /// <summary>
        /// Tu arriendo mientras compras (D7b-2a-3): cuánto aviso pide el contrato, cuándo avisaste y cuánto
        /// pagarías si te vas hoy. Vacío si no arriendas.
        /// </summary>
        public IReadOnlyList<string> Lease { get; set; } = new List<string>();

        /// <summary>El botón para avisarle al arrendador que te vas; vacío si no se puede (no arriendas, ya avisaste o no firmas la promesa).</summary>
        public string NoticeLabel { get; set; } = string.Empty;

        /// <summary>El dividendo de cada mes con sus seguros, en UF y en pesos, desde la firma; vacío si la pagaste al contado.</summary>
        public string Dividend { get; set; } = string.Empty;
    }
}
