using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// El canal de MiTubo de una persona del juego (no del jugador: el suyo llega con el paquete
    /// Creador de contenido). Lo abre alguien de tu gente con la probabilidad de
    /// <see cref="MiTuboRules.ChannelChance"/> y sube videos de su categoría.
    /// </summary>
    public sealed class MiTuboChannel
    {
        private readonly List<MiTuboVideo> _videos = new List<MiTuboVideo>();

        public MiTuboChannel(string categoryId, GameDate openedOn, int subscribers)
        {
            CategoryId = categoryId;
            OpenedOn = openedOn;
            Subscribers = subscribers;
        }

        /// <summary>De qué es el canal (una categoría de packs/*/mitubo/).</summary>
        public string CategoryId { get; }

        /// <summary>Cuándo lo abrió.</summary>
        public GameDate OpenedOn { get; }

        /// <summary>Cuántos suscriptores tiene (tú incluido, si te suscribiste).</summary>
        public int Subscribers { get; internal set; }

        /// <summary>Sus videos, del más viejo al más nuevo.</summary>
        public IReadOnlyList<MiTuboVideo> Videos => _videos;

        internal void Add(MiTuboVideo video) => _videos.Add(video);
    }
}
