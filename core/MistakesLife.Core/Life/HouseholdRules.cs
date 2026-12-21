using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Con quién vive una persona bajo el mismo techo (pantallas de tu familia, F4): la foto
    /// familiar de cada año y el árbol lo usan para saber quién está en tu casa.
    /// Mientras vive con su familia: el papá o la mamá con quien vive (según el cuidado
    /// personal), la pareja de ese papá si viven juntos, los hermanos y hermanastros menores
    /// que viven en esa misma casa y los abuelos si se cría con ellos. Si ya vive por su cuenta
    /// (arrienda, casa propia o se independizó): su pareja si viven juntos y sus hijos menores
    /// que viven con él o ella.
    /// </summary>
    public static class HouseholdRules
    {
        /// <summary>La marca de quien dejó la casa de su familia (la misma de la ficha).</summary>
        public const string IndependentFlag = "vive_independiente";

        /// <summary>Si ya no vive con su familia de origen.</summary>
        public static bool LivesOnOwn(Character person) =>
            person.Lease != null || HomeKeysRules.LivesInOwnHome(person) || person.Flags.Contains(IndependentFlag);

        /// <summary>Las personas vivas que viven con <paramref name="person"/>, sin contarla, ordenadas por edad (mayor primero).</summary>
        public static IReadOnlyList<Character> LivingWith(World world, Character person)
        {
            var found = new List<Character>();
            void Add(Character? other)
            {
                if (other != null && other.IsAlive && other.Id != person.Id && found.All(f => f.Id != other.Id))
                {
                    found.Add(other);
                }
            }

            if (LivesOnOwn(person))
            {
                if (CoupleRules.LivesWithPartner(world, person))
                {
                    Add(Find(world, person.PartnerId));
                }

                foreach (Character child in CustodyRules.MinorChildren(world, person).Where(c => CustodyRules.LivesWith(world, c, person)))
                {
                    Add(child);
                }

                return Ordered(found);
            }

            var homes = new List<Character>();
            if (person.Upbringing != Upbringing.Relatives && person.Upbringing != Upbringing.Residence)
            {
                foreach (int? id in new[] { person.MotherId, person.FatherId, person.SecondParentId })
                {
                    if (BirthFamilyRules.LivesWithParent(world, person, id))
                    {
                        homes.Add(world.GetCharacter(id!.Value));
                    }
                }
            }

            foreach (Character parent in homes)
            {
                Add(parent);
                if (CoupleRules.LivesWithPartner(world, parent))
                {
                    Character? partner = Find(world, parent.PartnerId);
                    Add(partner);
                    if (partner != null)
                    {
                        // Los hijos menores de la pareja de tu papá que viven con ella: tus hermanastros de la casa.
                        foreach (Character step in CustodyRules.MinorChildren(world, partner).Where(c => CustodyRules.LivesWith(world, c, partner)))
                        {
                            Add(step);
                        }
                    }
                }

                foreach (Character sibling in CustodyRules.MinorChildren(world, parent).Where(c => CustodyRules.LivesWith(world, c, parent)))
                {
                    Add(sibling);
                }
            }

            bool withGrandparents = person.Upbringing == Upbringing.WithGrandparents || person.Upbringing == Upbringing.Relatives;
            if (withGrandparents)
            {
                // Los abuelos de la casa son los papás de quien lo cría; si ya no vive con ninguno, los de su mamá.
                Character? raiser = homes.FirstOrDefault() ?? Find(world, person.MotherId) ?? Find(world, person.FatherId);
                foreach (int? id in new[] { raiser?.MotherId, raiser?.FatherId })
                {
                    Add(Find(world, id));
                }
            }

            return Ordered(found);
        }

        private static IReadOnlyList<Character> Ordered(List<Character> people) =>
            people.OrderBy(c => c.BirthDate.TotalWeeks).ThenBy(c => c.Id).ToList();

        private static Character? Find(World world, int? id) =>
            id.HasValue && world.TryGetCharacter(id.Value, out Character? found) ? found : null;
    }
}
