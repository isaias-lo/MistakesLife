using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un comentario en un video del jugador (MiTubo parte 3, "después de subir", boceto v3): de
    /// alguien de tu gente (con cara), de un desconocido (un nombre de usuario), de otro canal más
    /// grande, uno feo o uno de propaganda. El jugador lo puede marcar con corazón, fijarlo,
    /// responderlo, borrarlo o bloquear a quien lo escribió. Ver <see cref="MiTuboAfterRules"/>.
    /// </summary>
    public sealed class MiTuboComment
    {
        public MiTuboComment(string kind, string textKey, GameDate date)
        {
            Kind = kind;
            TextKey = textKey;
            Date = date;
        }

        /// <summary>Quién lo escribe: <see cref="MiTuboAfterRules.KindPeople"/>, <see cref="MiTuboAfterRules.KindFan"/>, <see cref="MiTuboAfterRules.KindRude"/>, <see cref="MiTuboAfterRules.KindSpam"/> o <see cref="MiTuboAfterRules.KindCreator"/>.</summary>
        public string Kind { get; }

        /// <summary>La clave del texto (un comentario de packs/*/mitubo/).</summary>
        public string TextKey { get; }

        /// <summary>Cuándo lo escribió.</summary>
        public GameDate Date { get; }

        /// <summary>La persona de tu vida que lo escribió, o null si es un desconocido u otro canal.</summary>
        public int? AuthorId { get; internal set; }

        /// <summary>El canal más grande que lo escribió (id de canales de packs/*/mitubo/), o null.</summary>
        public string? ChannelId { get; internal set; }

        /// <summary>Con qué se arma el nombre de usuario de un desconocido (siempre el mismo).</summary>
        public string Seed { get; internal set; } = string.Empty;

        /// <summary>Los me gusta que tiene.</summary>
        public int Likes { get; internal set; }

        /// <summary>Si le diste corazón.</summary>
        public bool Hearted { get; internal set; }

        /// <summary>Si lo fijaste arriba (uno por video).</summary>
        public bool Pinned { get; internal set; }

        /// <summary>Cómo le respondiste (<see cref="MiTuboAfterRules.ReplyTones"/>), o null.</summary>
        public string? Reply { get; internal set; }

        /// <summary>Si lo borraste.</summary>
        public bool Deleted { get; internal set; }

        /// <summary>Si bloqueaste a quien lo escribió (también queda borrado).</summary>
        public bool Blocked { get; internal set; }
    }
}
