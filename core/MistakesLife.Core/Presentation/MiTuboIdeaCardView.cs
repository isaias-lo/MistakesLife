using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una carta de idea para grabar, con quién sale y sus timbres.</summary>
    public sealed class MiTuboIdeaCardView
    {
        public MiTuboIdeaCardView(string id, string title, string detail, MiTuboCompanionView? with, IReadOnlyList<MiTuboTagView> tags)
        {
            Id = id;
            Title = title;
            Detail = detail;
            With = with;
            Tags = tags;
        }

        /// <summary>Id de la idea.</summary>
        public string Id { get; }

        /// <summary>La idea.</summary>
        public string Title { get; }

        /// <summary>Qué grabas.</summary>
        public string Detail { get; }

        /// <summary>Quien sale (si la carta pide a alguien).</summary>
        public MiTuboCompanionView? With { get; }

        /// <summary>Sus timbres.</summary>
        public IReadOnlyList<MiTuboTagView> Tags { get; }
    }
}
