using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Algo que pasó con un video del jugador y que llega como aviso (MiTubo parte 3): alguien de
    /// tu gente lo compartió o lo comentó, llegaste a una meta de vistas, tu jefe o jefa lo vio, o
    /// un canal más grande lo comentó. Ver <see cref="MiTuboAfterRules"/>.
    /// </summary>
    public sealed class MiTuboNews
    {
        public MiTuboNews(string kind, GameDate date)
        {
            Kind = kind;
            Date = date;
        }

        /// <summary>Qué pasó: <see cref="MiTuboAfterRules.NewsShared"/>, <see cref="MiTuboAfterRules.NewsCommented"/>, <see cref="MiTuboAfterRules.NewsGoal"/>, <see cref="MiTuboAfterRules.NewsBoss"/> o <see cref="MiTuboAfterRules.NewsCreator"/>.</summary>
        public string Kind { get; }

        /// <summary>Cuándo pasó.</summary>
        public GameDate Date { get; }

        /// <summary>La persona de tu vida, si fue alguien de tu gente o tu jefe.</summary>
        public int? PersonId { get; internal set; }

        /// <summary>El canal más grande que comentó, si fue uno.</summary>
        public string? ChannelId { get; internal set; }

        /// <summary>La meta de vistas a la que llegó (100, 1.000...), si es una meta.</summary>
        public int Number { get; internal set; }

        /// <summary>Si ya lo viste (abriste el video o tu canal).</summary>
        public bool Seen { get; internal set; }
    }
}
