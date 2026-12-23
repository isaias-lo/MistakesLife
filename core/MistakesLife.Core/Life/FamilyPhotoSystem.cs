using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Fase de sistemas (pantallas de tu familia, idea 3): cada año que cumples queda la foto de
    /// quienes viven contigo (<see cref="Character.FamilyPhotos"/>). Si falta la foto de tu edad
    /// (al empezar la vida o en un guardado viejo), se saca esa semana.
    /// </summary>
    public sealed class FamilyPhotoSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.foto_familiar";

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context) => Take(world, world.Player);

        /// <summary>Saca la foto del año si todavía no está. Devuelve si sacó una.</summary>
        public static bool Take(World world, Character person)
        {
            if (!person.IsAlive)
            {
                return false;
            }

            int age = person.AgeInYears(world.Date);
            if (person.FamilyPhotos.Any(p => p.Age == age))
            {
                return false;
            }

            person.FamilyPhotos.Add(new FamilyPhoto(world.Date, age, HouseholdRules.LivingWith(world, person).Select(c => c.Id).ToList(), person.Residence?.CommuneId ?? string.Empty));
            return true;
        }
    }
}
