using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// MiTubo, la app de videos, en su parte gratis: la portada (categorías, videos de tu gente y de
    /// desconocidos, cortos) y tu perfil de espectador (lo que ves, a quién sigues y, una sola vez,
    /// el aviso de que tu canal viene con el paquete Creador de contenido).
    /// </summary>
    public sealed class MiTuboView
    {
        public MiTuboView(IReadOnlyList<MiTuboChipView> chips, IReadOnlyList<MiTuboCardView> videos, IReadOnlyList<MiTuboCardView> shorts,
            int newVideos, string monthHours, int following, int followingPeople, IReadOnlyList<MiTuboChipView> mostWatched, bool showLock, bool hasAccount,
            HomeMemberView me, string myName)
        {
            Chips = chips;
            Videos = videos;
            Shorts = shorts;
            NewVideos = newVideos;
            MonthHours = monthHours;
            Following = following;
            FollowingPeople = followingPeople;
            MostWatched = mostWatched;
            ShowLock = showLock;
            HasAccount = hasAccount;
            Me = me;
            MyName = myName;
        }

        /// <summary>Los botones de arriba: Todo, Tu gente y las categorías que más te interesan.</summary>
        public IReadOnlyList<MiTuboChipView> Chips { get; }

        /// <summary>Los videos de la portada: los de tu gente primero (nuevos), mezclados con los de desconocidos del mes.</summary>
        public IReadOnlyList<MiTuboCardView> Videos { get; }

        /// <summary>Los cortos del mes.</summary>
        public IReadOnlyList<MiTuboCardView> Shorts { get; }

        /// <summary>Videos nuevos de tu gente desde la última vez.</summary>
        public int NewVideos { get; }

        /// <summary>Lo que viste este mes ("2 h 10 min").</summary>
        public string MonthHours { get; }

        /// <summary>A cuántos canales sigues, y cuántos son de tu gente.</summary>
        public int Following { get; }

        public int FollowingPeople { get; }

        /// <summary>Lo que más ves, de mayor a menor (hasta 3).</summary>
        public IReadOnlyList<MiTuboChipView> MostWatched { get; }

        /// <summary>Si muestra (por única vez) que crear tu canal viene con el paquete Creador de contenido.</summary>
        public bool ShowLock { get; }

        /// <summary>Si tienes cuenta (13 años o más).</summary>
        public bool HasAccount { get; }

        /// <summary>Tu figura, para tu cara en Tú.</summary>
        public HomeMemberView Me { get; }

        /// <summary>Tu nombre completo.</summary>
        public string MyName { get; }
    }
}
