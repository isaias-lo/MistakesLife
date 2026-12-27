using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>El grupo de la familia de Mensajito guardado (desde la versión 129).</summary>
    internal sealed class FamilyGroupData
    {
        public int JournalCursor { get; set; }

        public int Unread { get; set; }

        public string? Awaiting { get; set; }

        public int AwaitingFrom { get; set; }

        public int AwaitingSinceWeek { get; set; }

        public bool AwaitingSeen { get; set; }

        public int? LastAskedWeek { get; set; }

        public string? Pinned { get; set; }

        public int PinnedBy { get; set; }

        public int? SwappedWeek { get; set; }

        public int? AskedSwapWeek { get; set; }

        public List<GroupMessageData> Messages { get; set; } = new List<GroupMessageData>();

        public List<GroupSentData> Sent { get; set; } = new List<GroupSentData>();
    }
}
