using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El álbum de tu familia (idea 3): la foto de cada año en que alguien llegó o se fue, más la de
    /// hoy, y el recuerdo "Hace N años" (idea 31): la foto vieja más reciente donde tu casa era otra.
    /// </summary>
    public sealed class FamilyAlbumView
    {
        public FamilyAlbumView(IReadOnlyList<FamilyPhotoView> photos, FamilyPhotoView? flashback, int flashbackYears)
        {
            Photos = photos;
            Flashback = flashback;
            FlashbackYears = flashbackYears;
        }

        /// <summary>De la más vieja a la de hoy.</summary>
        public IReadOnlyList<FamilyPhotoView> Photos { get; }

        public FamilyPhotoView? Flashback { get; }

        /// <summary>Hace cuántos años fue el recuerdo (0 si no hay).</summary>
        public int FlashbackYears { get; }
    }
}
