using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Una foto lista para subir a Instante.</summary>
    public sealed class InstantOfferView
    {
        public InstantOfferView(int index, string photoId, string photo, string when, IReadOnlyList<string> captions, bool weighsOnHiring)
        {
            Index = index;
            PhotoId = photoId;
            Photo = photo;
            When = when;
            Captions = captions;
            WeighsOnHiring = weighsOnHiring;
        }

        /// <summary>Con qué número se sube o se descarta.</summary>
        public int Index { get; }

        /// <summary>Id de la foto (para dibujarla).</summary>
        public string PhotoId { get; }

        /// <summary>Qué se ve en la foto.</summary>
        public string Photo { get; }

        /// <summary>Cuándo pasó ("esta semana").</summary>
        public string When { get; }

        /// <summary>Los textos que se le pueden poner, en orden (su número es el que se manda al subir).</summary>
        public IReadOnlyList<string> Captions { get; }

        /// <summary>Si es de las que una empresa mira con malos ojos si la ven "Todos": la pantalla avisa.</summary>
        public bool WeighsOnHiring { get; }
    }
}
