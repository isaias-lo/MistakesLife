using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Los votos de una encuesta del grupo (idea 36): quién va y quién no, el jugador incluido si votó.</summary>
    public sealed class GroupPollView
    {
        public GroupPollView(IReadOnlyList<int> yes, IReadOnlyList<int> no)
        {
            Yes = yes;
            No = no;
        }

        public IReadOnlyList<int> Yes { get; }

        public IReadOnlyList<int> No { get; }
    }
}
