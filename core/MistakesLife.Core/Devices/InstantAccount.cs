using System;
using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// La cuenta de Instante de un personaje: las fotos que puede subir, las que subió y los me
    /// gusta que recibió. Como el correo, es una cuenta: si pierde el celular no se pierden sus
    /// fotos. Ver <see cref="InstanteSystem"/>.
    /// </summary>
    public sealed class InstantAccount
    {
        /// <summary>Cuántas fotos por subir guarda a la vez; al pasarse, se olvida la más vieja.</summary>
        public const int MaxOffers = 3;

        private readonly List<InstantOffer> _offers = new List<InstantOffer>();
        private readonly List<InstantPost> _posts = new List<InstantPost>();

        /// <param name="journalCursor">Hasta qué línea del diario del mundo ya se revisó (al crearla, el largo del diario).</param>
        public InstantAccount(int journalCursor)
        {
            if (journalCursor < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(journalCursor));
            }

            JournalCursor = journalCursor;
        }

        /// <summary>Hasta qué línea del diario del mundo ya se revisó.</summary>
        public int JournalCursor { get; internal set; }

        /// <summary>Cuántos me gusta ya vio el jugador (los que siguen son avisos nuevos).</summary>
        public int LikesSeen { get; internal set; }

        /// <summary>Las fotos listas para subir, de la más vieja a la más nueva.</summary>
        public IReadOnlyList<InstantOffer> Offers => _offers;

        /// <summary>Las fotos que subió, en el orden en que las subió.</summary>
        public IReadOnlyList<InstantPost> Posts => _posts;

        /// <summary>Todos los me gusta recibidos.</summary>
        public int TotalLikes => _posts.Sum(p => p.Likes.Count);

        /// <summary>Me gusta que todavía no vio.</summary>
        public int UnseenLikes => Math.Max(0, TotalLikes - LikesSeen);

        internal void Offer(InstantOffer offer)
        {
            _offers.RemoveAll(o => o.PhotoId == offer.PhotoId);
            _offers.Add(offer);
            while (_offers.Count > MaxOffers)
            {
                _offers.RemoveAt(0);
            }
        }

        internal void RemoveOffer(InstantOffer offer) => _offers.Remove(offer);

        internal void Add(InstantPost post) => _posts.Add(post);

        /// <summary>Para leer un guardado.</summary>
        internal void Restore(InstantOffer? offer, InstantPost? post)
        {
            if (offer != null)
            {
                _offers.Add(offer);
            }

            if (post != null)
            {
                _posts.Add(post);
            }
        }
    }
}
