using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Un mensaje del grupo de la familia guardado (desde la versión 128).</summary>
    internal sealed class GroupMessageData
    {
        public int Week { get; set; }

        public string TextKey { get; set; } = string.Empty;

        public int AuthorId { get; set; }

        /// <summary>Quiénes votaron que sí, o null si nadie.</summary>
        public List<int>? Yes { get; set; }

        /// <summary>Quiénes votaron que no, o null si nadie.</summary>
        public List<int>? No { get; set; }

        /// <summary>Quiénes salen en la foto, o null si no es una foto.</summary>
        public List<int>? PhotoIds { get; set; }

        public bool PhotoDue { get; set; }

        public int? AboutId { get; set; }
    }
}
