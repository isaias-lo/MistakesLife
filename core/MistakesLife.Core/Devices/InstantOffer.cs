using MistakesLife.Core.Time;

namespace MistakesLife.Core.Devices
{
    /// <summary>Una foto lista para subir a Instante: algo que te pasó y que todavía no decides si muestras.</summary>
    public sealed class InstantOffer
    {
        public InstantOffer(string photoId, GameDate date)
        {
            PhotoId = photoId;
            Date = date;
        }

        /// <summary>La foto (id de packs/*/instante/).</summary>
        public string PhotoId { get; }

        /// <summary>Cuándo pasó lo que muestra la foto.</summary>
        public GameDate Date { get; }
    }
}
