namespace MistakesLife.Core.Presentation
{
    /// <summary>Una foto que subiste a Instante.</summary>
    public sealed class InstantPostView
    {
        public InstantPostView(int index, string photoId, string photo, string caption, string when, bool isPublic, bool archived, int likes, string likedBy, bool weighsOnHiring)
        {
            Index = index;
            PhotoId = photoId;
            Photo = photo;
            Caption = caption;
            When = when;
            IsPublic = isPublic;
            Archived = archived;
            Likes = likes;
            LikedBy = likedBy;
            WeighsOnHiring = weighsOnHiring;
        }

        /// <summary>Con qué número se archiva o se cambia quién la ve.</summary>
        public int Index { get; }

        public string PhotoId { get; }

        /// <summary>Qué se ve en la foto.</summary>
        public string Photo { get; }

        /// <summary>El texto que le pusiste, o vacío.</summary>
        public string Caption { get; }

        public string When { get; }

        /// <summary>Si la ven "Todos"; si no, solo tu gente.</summary>
        public bool IsPublic { get; }

        public bool Archived { get; }

        public int Likes { get; }

        /// <summary>"Le gusta a tu mamá, Javiera Soto y 4 más", o vacío si nadie.</summary>
        public string LikedBy { get; }

        /// <summary>Si una empresa la miraría con malos ojos (cuando la ven "Todos").</summary>
        public bool WeighsOnHiring { get; }
    }
}
