using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un video abierto en MiTubo, como en una app de verdad: sus cifras, el canal, lo que puedes
    /// hacer (me gusta, suscribirte, compartir, apoyar, comentar) y los comentarios de todos.
    /// </summary>
    public sealed class MiTuboWatchView
    {
        public MiTuboWatchView(MiTuboCardView video, string subscribers, int likes, int commentCount, bool liked, bool subscribed,
            bool canInteract, bool canComment, IReadOnlyList<string> tones, IReadOnlyList<string> toneNames, IReadOnlyList<MiTuboContactView> shareTo, bool shared,
            IReadOnlyList<string> supportAmounts, string supported, IReadOnlyList<MiTuboCommentView> comments, int moreComments, string lockReason)
        {
            Video = video;
            Subscribers = subscribers;
            Likes = likes;
            CommentCount = commentCount;
            Liked = liked;
            Subscribed = subscribed;
            CanInteract = canInteract;
            CanComment = canComment;
            Tones = tones;
            ToneNames = toneNames;
            ShareTo = shareTo;
            Shared = shared;
            SupportAmounts = supportAmounts;
            Supported = supported;
            Comments = comments;
            MoreComments = moreComments;
            LockReason = lockReason;
        }

        public MiTuboCardView Video { get; }

        /// <summary>"312 suscriptores".</summary>
        public string Subscribers { get; }

        public int Likes { get; }

        public int CommentCount { get; }

        public bool Liked { get; }

        public bool Subscribed { get; }

        /// <summary>Si tienes cuenta (desde los 13): me gusta, suscribirte, compartir.</summary>
        public bool CanInteract { get; }

        /// <summary>Si todavía puedes comentar este video (uno por video).</summary>
        public bool CanComment { get; }

        /// <summary>Las formas de comentar (las claves de <see cref="Devices.MiTuboRules.Tones"/>).</summary>
        public IReadOnlyList<string> Tones { get; }

        /// <summary>El nombre corto de cada forma de comentar, en el mismo orden ("Apoyar", "Bromear", "Un consejo").</summary>
        public IReadOnlyList<string> ToneNames { get; }

        /// <summary>A quién se lo puedes mandar por Mensajito (vacío si ya lo compartiste o no tienes Mensajito).</summary>
        public IReadOnlyList<MiTuboContactView> ShareTo { get; }

        public bool Shared { get; }

        /// <summary>Los montos con que puedes apoyar ("$1.000"), vacío si no se puede (no es de tu gente, eres menor o ya lo apoyaste).</summary>
        public IReadOnlyList<string> SupportAmounts { get; }

        /// <summary>Con cuánto lo apoyaste, o vacío.</summary>
        public string Supported { get; }

        /// <summary>Los comentarios: el tuyo primero, luego tu gente y desconocidos.</summary>
        public IReadOnlyList<MiTuboCommentView> Comments { get; }

        /// <summary>Cuántos comentarios más tiene (que no se muestran).</summary>
        public int MoreComments { get; }

        /// <summary>Por qué no puedes dar me gusta ni comentar (eres menor de 13), o vacío.</summary>
        public string LockReason { get; }
    }
}
