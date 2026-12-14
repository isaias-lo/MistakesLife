using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>"Tu vida" entera: lo que te espera arriba (de todos los grupos juntos) y los cinco grupos.</summary>
    public sealed class LifeGroupsView
    {
        public LifeGroupsView(IReadOnlyList<LifeWaitingView> waiting, IReadOnlyList<LifeGroupView> groups)
        {
            Waiting = waiting;
            Groups = groups;
        }

        public IReadOnlyList<LifeWaitingView> Waiting { get; }

        public IReadOnlyList<LifeGroupView> Groups { get; }
    }
}
