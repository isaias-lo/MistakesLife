using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// En qué van los papeles de la casa que compra (D7b-2): la promesa en la notaría (la garantía,
    /// la fecha límite para firmar y las cláusulas que pidió), la tasación del banco y el estudio de
    /// títulos. Nace cuando decide cómo la paga y vive dentro de <see cref="HomePurchase"/>.
    /// </summary>
    public sealed class HomePaperwork
    {
        public HomePaperwork(GameDate promiseDate)
        {
            PromiseDate = promiseDate;
        }

        /// <summary>La semana de la firma de la promesa en la notaría.</summary>
        public GameDate PromiseDate { get; }

        /// <summary>Hasta cuándo vale la preaprobación del banco (null si la paga al contado).</summary>
        public GameDate? ApprovalExpires { get; set; }

        /// <summary>Si ya firmó la promesa.</summary>
        public bool PromiseSigned { get; set; }

        /// <summary>La semana límite para firmar la escritura, desde que firmó la promesa.</summary>
        public GameDate? SigningDeadline { get; set; }

        /// <summary>La garantía que dejó al firmar la promesa, en pesos de ese día.</summary>
        public decimal Deposit { get; set; }

        /// <summary>Si la promesa dice que le devuelven la garantía si el banco no presta.</summary>
        public bool RefundClause { get; set; }

        /// <summary>La cláusula que pidió y los dueños todavía no contestan ("devolucion" o "plazo"), o null.</summary>
        public string? AskedClause { get; set; }

        /// <summary>La semana en que los dueños contestan la cláusula o la rebaja que pidió.</summary>
        public GameDate? AnswerDate { get; set; }

        /// <summary>Si los dueños ya le dijeron que no a una cláusula (en la promesa ya no la puede volver a pedir).</summary>
        public bool ClauseRefused { get; set; }

        /// <summary>La semana en que llega la tasación del banco.</summary>
        public GameDate? AppraisalDate { get; set; }

        /// <summary>En cuánto tasó el banco la casa, en la unidad del país; null si todavía no tasa (o la paga al contado).</summary>
        public decimal? AppraisalUnit { get; set; }

        /// <summary>Si pidió a los dueños bajar el precio a lo que dio la tasación y espera su respuesta.</summary>
        public bool DiscountAsked { get; set; }

        /// <summary>Si los dueños ya le dijeron que no a la rebaja.</summary>
        public bool DiscountRefused { get; set; }

        /// <summary>La semana en que termina el estudio de títulos (o en que los dueños terminan de arreglarlo).</summary>
        public GameDate? TitlesDate { get; set; }

        /// <summary>El problema que encontró el estudio de títulos ("ampliacion" o "posesion_efectiva"), o null.</summary>
        public string? TitleProblem { get; set; }

        /// <summary>Si está esperando que los dueños arreglen el problema de los títulos.</summary>
        public bool WaitingFix { get; set; }

        /// <summary>Si los títulos ya están limpios (o el banco aceptó seguir con lo que hay).</summary>
        public bool TitlesDone { get; set; }

        /// <summary>
        /// La decisión que lo espera (detiene el tiempo): "promesa", "clausula_no", "tasacion_baja"
        /// o "titulos"; null si no tiene nada que decidir.
        /// </summary>
        public string? Pending { get; set; }

        /// <summary>Desde qué semana espera esa decisión.</summary>
        public GameDate? PendingSince { get; set; }
    }
}
