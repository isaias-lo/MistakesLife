using MistakesLife.Core.Characters;

namespace MistakesLife.Core.Worlds
{
    /// <summary>
    /// Lo que el jugador fija en "Crear tu vida" (P4c): país, ciudad, comuna, nombre, sexo y con
    /// quién nace. Lo que queda en null sale al azar como en cualquier vida. La clase social no se
    /// elige: sale de la comuna, como en la vida real.
    /// </summary>
    public sealed class BirthChoice
    {
        public string? CountryId { get; set; }

        public string? CityId { get; set; }

        public string? CommuneId { get; set; }

        /// <summary>Solo el nombre de pila: los apellidos son los de su familia.</summary>
        public string? FirstName { get; set; }

        public Sex? Sex { get; set; }

        /// <summary>Con quién nace: una de <see cref="Content.BirthFamilyDefinition.HomeKeys"/>.</summary>
        public string? Home { get; set; }

        public BirthChoice Copy() => (BirthChoice)MemberwiseClone();
    }
}
