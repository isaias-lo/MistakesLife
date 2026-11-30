using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>La cuenta de Instante guardada (desde la versión 64).</summary>
    internal sealed class InstantAccountData
    {
        public int JournalCursor { get; set; }

        public int LikesSeen { get; set; }

        public List<InstantOfferData> Offers { get; set; } = new List<InstantOfferData>();

        public List<InstantPostData> Posts { get; set; } = new List<InstantPostData>();
    }
}
