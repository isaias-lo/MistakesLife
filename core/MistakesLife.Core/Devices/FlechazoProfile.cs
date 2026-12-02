using System;
using System.Collections.Generic;
using MistakesLife.Core.Characters;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Un perfil de Flechazo: lo que muestra una app de citas de verdad (nombre, edad, en qué anda,
    /// su comuna, qué busca, sus gustos y su foto). Todavía no es una persona del mundo: nace como
    /// persona solo si hacen match (ver <see cref="FlechazoRules.Like"/>), con estos mismos datos.
    /// Su carácter, su salud y su plata no se ven: se descubren en las citas.
    /// </summary>
    public sealed class FlechazoProfile
    {
        private readonly List<string> _interests;

        public FlechazoProfile(string key, string firstName, string lastName, Sex sex, Gender gender, int age, string communeId,
            WorkStatus work, string? careerId, IEnumerable<string> interests, string lookingFor, int looks)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            FirstName = firstName;
            LastName = lastName;
            Sex = sex;
            Gender = gender;
            Age = age;
            CommuneId = communeId;
            Work = work;
            CareerId = careerId;
            _interests = new List<string>(interests);
            LookingFor = lookingFor;
            Looks = looks;
        }

        /// <summary>De dónde sale su azar (su cara y, si hacen match, el resto de la persona): siempre el mismo.</summary>
        public string Key { get; }

        public string FirstName { get; }

        public string LastName { get; }

        public Sex Sex { get; }

        public Gender Gender { get; }

        /// <summary>Su edad en años la semana que apareció.</summary>
        public int Age { get; }

        /// <summary>Su comuna (de la ciudad del jugador).</summary>
        public string CommuneId { get; }

        /// <summary>En qué anda: trabaja, busca pega, estudia o nada de eso.</summary>
        public WorkStatus Work { get; }

        /// <summary>Si trabaja en una de las pegas del juego, su carrera u oficio; si no, null.</summary>
        public string? CareerId { get; }

        /// <summary>Sus gustos (ids de packs/*/flechazo/gustos), en el orden en que los muestra.</summary>
        public IReadOnlyList<string> Interests => _interests;

        /// <summary>Qué busca: una de <see cref="FlechazoRules.LookingForKeys"/>.</summary>
        public string LookingFor { get; }

        /// <summary>Su apariencia (0 a 100): se ve en su foto y pesa en si le gustas.</summary>
        public int Looks { get; }

        /// <summary>Qué hizo el jugador con este perfil.</summary>
        public FlechazoProfileState State { get; internal set; }

        /// <summary>Si hicieron match, el id de la persona que nació; si no, null.</summary>
        public int? PersonId { get; internal set; }
    }
}
