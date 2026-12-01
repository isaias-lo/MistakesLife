using System.Collections.Generic;

namespace MistakesLife.Core.Saving
{
    /// <summary>Un perfil de Flechazo guardado (desde la versión 68).</summary>
    internal sealed class FlechazoProfileData
    {
        public string Key { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Sex { get; set; } = string.Empty;

        public string Gender { get; set; } = string.Empty;

        public int Age { get; set; }

        public string CommuneId { get; set; } = string.Empty;

        public string Work { get; set; } = string.Empty;

        public string? CareerId { get; set; }

        public List<string> Interests { get; set; } = new List<string>();

        public string LookingFor { get; set; } = string.Empty;

        public int Looks { get; set; }

        public string State { get; set; } = string.Empty;

        public int? PersonId { get; set; }
    }
}
