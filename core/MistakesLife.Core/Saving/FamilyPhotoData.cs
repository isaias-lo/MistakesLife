using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Una foto familiar del año (pantallas de tu familia), como se guarda.</summary>
    internal sealed class FamilyPhotoData
    {
        public int Week { get; set; }

        public int Age { get; set; }

        public List<int>? People { get; set; }

        public string? CommuneId { get; set; }
    }
}
