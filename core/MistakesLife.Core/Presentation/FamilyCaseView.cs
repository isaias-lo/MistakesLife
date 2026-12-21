using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La carpeta del caso de familia (pantallas de tu familia, idea 6): cuando tus papás se separan,
    /// el tribunal deja por escrito con quién vives, cómo ves al otro y la pensión de alimentos.
    /// </summary>
    public sealed class FamilyCaseView
    {
        public FamilyCaseView(string court, string caseNumber, int? motherId, int? fatherId, IReadOnlyList<FamilyCasePaperView> papers)
        {
            Court = court;
            CaseNumber = caseNumber;
            MotherId = motherId;
            FatherId = fatherId;
            Papers = papers;
        }

        /// <summary>"Juzgado de Familia de Puente Alto".</summary>
        public string Court { get; }

        /// <summary>El número de la causa ("C-1204").</summary>
        public string CaseNumber { get; }

        public int? MotherId { get; }

        public int? FatherId { get; }

        public IReadOnlyList<FamilyCasePaperView> Papers { get; }
    }
}
