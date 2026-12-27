using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Las conversaciones de Mensajito guardadas (desde la versión 17).</summary>
    internal sealed class ChatInboxData
    {
        public int JournalCursor { get; set; }

        public List<ChatData> Chats { get; set; } = new List<ChatData>();

        /// <summary>El grupo de su familia, o null (desde la versión 130).</summary>
        public FamilyGroupData? Family { get; set; }
    }
}
