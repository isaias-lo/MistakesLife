using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Algo que el jugador puede contestar en el grupo, con lo que sube y lo que baja.</summary>
    public sealed class GroupReplyView
    {
        public GroupReplyView(string text, IReadOnlyList<GroupEffectView> effects)
        {
            Text = text;
            Effects = effects;
        }

        public string Text { get; }

        public IReadOnlyList<GroupEffectView> Effects { get; }
    }
}
