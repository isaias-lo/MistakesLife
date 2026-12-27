using System;
using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un mensaje del grupo de la familia: quién lo escribió (el id del jugador si es suyo), su clave de texto, los votos
    /// si es una encuesta (idea 36), quiénes salen si es una foto y de quién habla, si nombra a alguien.
    /// </summary>
    public sealed class GroupMessage
    {
        public GroupMessage(GameDate date, string textKey, int authorId)
        {
            Date = date;
            TextKey = textKey ?? throw new ArgumentNullException(nameof(textKey));
            AuthorId = authorId;
        }

        public GameDate Date { get; }

        public string TextKey { get; }

        public int AuthorId { get; }

        /// <summary>Quiénes votaron que van.</summary>
        public List<int> Yes { get; } = new List<int>();

        /// <summary>Quiénes votaron que no pueden.</summary>
        public List<int> No { get; } = new List<int>();

        /// <summary>Quiénes salen en la foto que trae, o vacío.</summary>
        public List<int> PhotoIds { get; } = new List<int>();

        /// <summary>Si después de esta encuesta todavía tiene que llegar la foto.</summary>
        public bool PhotoDue { get; set; }

        /// <summary>De quién habla ("{amigo}"), o null.</summary>
        public int? AboutId { get; set; }
    }
}
