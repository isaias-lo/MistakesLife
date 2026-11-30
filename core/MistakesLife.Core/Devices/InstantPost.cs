using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>Una foto que el jugador subió a Instante, con su texto, quién la ve y sus me gusta.</summary>
    public sealed class InstantPost
    {
        private readonly List<InstantLike> _likes = new List<InstantLike>();

        public InstantPost(string photoId, GameDate date, int captionIndex, bool isPublic)
        {
            PhotoId = photoId;
            Date = date;
            CaptionIndex = captionIndex;
            IsPublic = isPublic;
        }

        /// <summary>La foto (id de packs/*/instante/).</summary>
        public string PhotoId { get; }

        /// <summary>Cuándo la subió.</summary>
        public GameDate Date { get; }

        /// <summary>Cuál de los textos de la foto eligió, o -1 si la subió sin texto.</summary>
        public int CaptionIndex { get; }

        /// <summary>Si la ven "Todos" (también una empresa que revisa tus redes); si no, solo tu gente.</summary>
        public bool IsPublic { get; internal set; }

        /// <summary>Si la archivó: ya no la ve nadie más, pero quien la vio, la vio.</summary>
        public bool Archived { get; internal set; }

        /// <summary>Los me gusta, del primero al último.</summary>
        public IReadOnlyList<InstantLike> Likes => _likes;

        internal bool LikedBy(int personId) => _likes.Exists(l => l.PersonId == personId);

        internal void Add(InstantLike like) => _likes.Add(like);
    }
}
