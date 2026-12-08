using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cuando tu arrendatario no paga (D7b-3b-2, bocetos aprobados el 08-12-2026): cuánto te debe, cuántos
    /// meses cubre tu garantía (idea 2), el cobro paso a paso (idea 1) y las decisiones que te quedan.
    /// </summary>
    public sealed class RentTroubleView
    {
        /// <summary>"atrasado", "cobrado", "cuotas" o "juicio".</summary>
        public string Stage { get; set; } = string.Empty;

        /// <summary>"Te debe 3 meses".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>El timbre del recibo del mes ("ATRASADO", "EN JUICIO", "EN CUOTAS").</summary>
        public string Stamp { get; set; } = string.Empty;

        public string OwedTitle { get; set; } = string.Empty;

        public string Owed { get; set; } = string.Empty;

        /// <summary>La segunda caja: el abogado (antes de demandar), lo que pierdes al mes (en el juicio) o la cuota.</summary>
        public string CostTitle { get; set; } = string.Empty;

        public string Cost { get; set; } = string.Empty;

        /// <summary>Qué tan llena va la barra de cada caja (la mayor de las dos, llena).</summary>
        public double OwedShare { get; set; } = 1;

        public double CostShare { get; set; }

        /// <summary>"Tu garantía cubre" (idea 2).</summary>
        public string CoversTitle { get; set; } = string.Empty;

        /// <summary>Cuántos meses de arriendo cubre la garantía, y cuántos debe: la tira se dibuja con los dos.</summary>
        public int MonthsCovered { get; set; }

        public int MonthsOwed { get; set; }

        /// <summary>"1 mes" o "2 meses": lo que cubre, en palabras.</summary>
        public string CoversLabel { get; set; } = string.Empty;

        /// <summary>El cobro o el juicio paso a paso (idea 1).</summary>
        public IReadOnlyList<RentStepView> Steps { get; set; } = new List<RentStepView>();

        /// <summary>La ley con que se cobra ("Ley 21.461 «Devuélveme mi casa»").</summary>
        public string Law { get; set; } = string.Empty;

        public bool CanDemand { get; set; }

        public bool CanOffer { get; set; }

        public bool CanSue { get; set; }

        public bool CanEarly { get; set; }

        /// <summary>Lo que dice el botón de demandar ("Demandar · abogado $450.000").</summary>
        public string SueLabel { get; set; } = string.Empty;

        public string DemandLabel { get; set; } = string.Empty;

        public string OfferLabel { get; set; } = string.Empty;

        public string EarlyLabel { get; set; } = string.Empty;

        /// <summary>Una nota bajo las decisiones ("Si aceptas cuotas, paga 3 cuotas de $280.000 además del arriendo").</summary>
        public string Note { get; set; } = string.Empty;
    }
}
