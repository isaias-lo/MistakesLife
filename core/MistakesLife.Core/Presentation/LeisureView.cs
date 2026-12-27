using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La ventanita de Tiempo libre (D16c-B2): cuánto te queda, dos planes con cara y los grupos con sus íconos.</summary>
    public sealed class LeisureView
    {
        public LeisureView(FreeTimeView freeTime, IReadOnlyList<LeisurePlanView> plans, IReadOnlyList<LeisureGroupView> groups)
        {
            FreeTime = freeTime;
            Plans = plans;
            Groups = groups;
        }

        public FreeTimeView FreeTime { get; }

        public IReadOnlyList<LeisurePlanView> Plans { get; }

        public IReadOnlyList<LeisureGroupView> Groups { get; }
    }
}
