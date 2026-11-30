using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una foto subida a Instante, guardada con sus me gusta.</summary>
    internal sealed class InstantPostData
    {
        public string PhotoId { get; set; } = string.Empty;

        public int Week { get; set; }

        public int CaptionIndex { get; set; }

        public bool IsPublic { get; set; }

        public bool Archived { get; set; }

        public List<InstantLikeData> Likes { get; set; } = new List<InstantLikeData>();
    }
}
