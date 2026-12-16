using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu canal de MiTubo (pestaña Tú): el candado del paquete, abrirlo o tu canal con sus videos y lo que puedes descubrir.</summary>
    public sealed class MiTuboChannelView
    {
        public MiTuboChannelView(bool hasPack, string blocked, bool hasChannel, IReadOnlyList<MiTuboChoiceView> names, string name, string since, string subscribers, int subscriberCount, int hours, string streak, IReadOnlyList<MiTuboOwnCardView> videos, IReadOnlyList<MiTuboFoundView> found, HomeMemberView me, int freeTime)
        {
            HasPack = hasPack;
            Blocked = blocked;
            HasChannel = hasChannel;
            Names = names;
            Name = name;
            Since = since;
            Subscribers = subscribers;
            SubscriberCount = subscriberCount;
            Hours = hours;
            Streak = streak;
            Videos = videos;
            Found = found;
            Me = me;
            FreeTime = freeTime;
        }

        /// <summary>Si tiene el paquete Creador de contenido.</summary>
        public bool HasPack { get; }

        /// <summary>Por qué no puede abrir canal todavía (vacío si puede).</summary>
        public string Blocked { get; }

        /// <summary>Si ya lo abrió.</summary>
        public bool HasChannel { get; }

        /// <summary>Los nombres que puede elegir (si no tiene canal).</summary>
        public IReadOnlyList<MiTuboChoiceView> Names { get; }

        /// <summary>El nombre de su canal.</summary>
        public string Name { get; }

        /// <summary>Desde cuándo.</summary>
        public string Since { get; }

        /// <summary>Sus suscriptores, en texto.</summary>
        public string Subscribers { get; }

        /// <summary>Sus suscriptores.</summary>
        public int SubscriberCount { get; }

        /// <summary>Las horas vistas en 12 meses.</summary>
        public int Hours { get; }

        /// <summary>Su racha.</summary>
        public string Streak { get; }

        /// <summary>Sus videos, del más nuevo al más viejo.</summary>
        public IReadOnlyList<MiTuboOwnCardView> Videos { get; }

        /// <summary>Lo que descubrió y lo que falta.</summary>
        public IReadOnlyList<MiTuboFoundView> Found { get; }

        /// <summary>Su cara.</summary>
        public HomeMemberView Me { get; }

        /// <summary>El tiempo libre que le queda este mes.</summary>
        public int FreeTime { get; }
    }
}
