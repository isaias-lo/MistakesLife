using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Con quién nace el jugador (campo "familia_al_nacer" del país): con mamá y papá, solo con
    /// su mamá (a veces sin papá reconocido), solo con su papá, con su familia sin sus papás o en
    /// una residencia; a veces en la casa de sus abuelos; y cuántos hermanos mayores tiene. Todo
    /// con las proporciones reales del país. Lo bueno y lo malo de cada familia no es un premio
    /// ni un castigo: sale de la vida misma (cuántos sueldos entran, con quién compartes pieza,
    /// a quién despides antes). La familia cambia después con los años (parte 2).
    /// </summary>
    public static class BirthFamilyRules
    {
        /// <summary>Cómo nacía todo jugador antes: con mamá y papá juntos, sin hermanos.</summary>
        public static readonly BirthStart Classic = new BirthStart(BirthFamilyDefinition.Both, true, false, 0);

        /// <summary>
        /// Decide cómo empieza la familia. Sin "familia_al_nacer" en el país, como siempre
        /// (<see cref="Classic"/>).
        /// </summary>
        public static BirthStart Choose(BirthFamilyDefinition? data, GameRandom random) => Choose(data, random, null);

        /// <summary>
        /// Igual, pero con quién nace ya elegido en "Crear tu vida" (<paramref name="home"/>, una de
        /// <see cref="BirthFamilyDefinition.HomeKeys"/>); si el papá lo reconoce, los abuelos y los
        /// hermanos siguen saliendo con los datos reales del país. Con null, todo al azar.
        /// </summary>
        public static BirthStart Choose(BirthFamilyDefinition? data, GameRandom random, string? home)
        {
            if (home != null && !BirthFamilyDefinition.HomeKeys.Contains(home))
            {
                throw new System.ArgumentException("No es una forma de nacer: " + home, nameof(home));
            }

            if (data == null)
            {
                return home == null ? Classic
                    : new BirthStart(home, home == BirthFamilyDefinition.Both || home == BirthFamilyDefinition.FatherOnly, false, 0);
            }

            if (home == null)
            {
                IReadOnlyList<string> keys = BirthFamilyDefinition.HomeKeys;
                List<int> weights = keys.Select(k => data.Homes.TryGetValue(k, out int w) ? w : 0).ToList();
                home = keys[random.PickWeightedIndex(weights)];
            }

            // Con su papá en la casa, el papá lo reconoce; sin él, a veces no.
            bool fatherAtHome = home == BirthFamilyDefinition.Both || home == BirthFamilyDefinition.FatherOnly;
            bool fatherKnown = fatherAtHome || !random.Chance(data.FatherUnknown);

            // Solo quien vive con su mamá o su papá puede vivir de allegado en la casa de sus abuelos.
            bool withParent = fatherAtHome || home == BirthFamilyDefinition.MotherOnly;
            bool withGrandparents = withParent && random.Chance(data.WithGrandparents);

            int siblings = random.PickWeightedIndex(data.OlderSiblings);
            return new BirthStart(home, fatherKnown, withGrandparents, siblings);
        }

        /// <summary>
        /// Arma la familia ya decidida alrededor del jugador recién nacido: une a sus papás si
        /// viven juntos, dice con quién vive, crea a los abuelos que lo crían o en cuya casa vive y
        /// a sus hermanos mayores.
        /// </summary>
        public static void Arrange(World world, CountryDefinition country, Character player, Character mother, Character? father, BirthStart start, GameRandom random)
        {
            switch (start.Home)
            {
                case BirthFamilyDefinition.Both:
                    mother.PartnerId = father!.Id;
                    father.PartnerId = mother.Id;
                    break;
                case BirthFamilyDefinition.MotherOnly:
                    player.LivesWithId = mother.Id;
                    break;
                case BirthFamilyDefinition.FatherOnly:
                    player.LivesWithId = father!.Id;
                    break;
                case BirthFamilyDefinition.Relatives:
                    // Casi siempre la familia de acogida es la abuela (73 % son familia extensa en Chile).
                    (Character grandmother, _) = CreateGrandparents(world, country, mother, random.Fork("abuelos"));
                    player.LivesWithId = grandmother.Id;
                    player.Upbringing = Upbringing.Relatives;
                    break;
                case BirthFamilyDefinition.Residence:
                    player.Upbringing = Upbringing.Residence;
                    break;
            }

            if (start.WithGrandparents)
            {
                // Los abuelos de la casa son los papás de quien lo cría: de su papá si vive solo con él.
                Character parent = start.Home == BirthFamilyDefinition.FatherOnly ? father! : mother;
                CreateGrandparents(world, country, parent, random.Fork("abuelos"));
                player.Upbringing = Upbringing.WithGrandparents;
            }

            CreateOlderSiblings(world, country, player, mother, father, start.OlderSiblings, random.Fork("hermanos"));
        }

        /// <summary>
        /// Si su mamá y su papá viven y son pareja entre ellos (jugador.padres_juntos): todavía no se
        /// separan. Falso si falta uno de los dos.
        /// </summary>
        public static bool ParentsTogether(World world, Character child)
        {
            if (!child.MotherId.HasValue || !child.FatherId.HasValue
                || !world.TryGetCharacter(child.MotherId.Value, out Character? mother)
                || !world.TryGetCharacter(child.FatherId.Value, out Character? father))
            {
                return false;
            }

            return mother.IsAlive && father.IsAlive && mother.PartnerId == father.Id;
        }

        /// <summary>
        /// Si vive en la casa de ese papá o esa mamá (jugador.vive_con_mama, .vive_con_papa): no si
        /// lo cría su familia o una residencia, ni si el papá no existe o murió; si sus papás están
        /// separados, según con quién quedó (ver <see cref="CustodyRules.LivesWith"/>).
        /// </summary>
        public static bool LivesWithParent(World world, Character child, int? parentId)
        {
            if (!parentId.HasValue || child.Upbringing == Upbringing.Relatives || child.Upbringing == Upbringing.Residence
                || !world.TryGetCharacter(parentId.Value, out Character? parent) || !parent.IsAlive)
            {
                return false;
            }

            return CustodyRules.LivesWith(world, child, parent);
        }

        /// <summary>
        /// Cuántos abuelos vivos tiene (jugador.abuelos_vivos): los papás de su mamá y de su papá.
        /// </summary>
        public static int LivingGrandparents(World world, Character child)
        {
            int count = 0;
            foreach (int? parentId in new[] { child.MotherId, child.FatherId, child.SecondParentId })
            {
                if (!parentId.HasValue || !world.TryGetCharacter(parentId.Value, out Character? parent))
                {
                    continue;
                }

                foreach (int? id in new[] { parent.MotherId, parent.FatherId, parent.SecondParentId })
                {
                    if (id.HasValue && world.TryGetCharacter(id.Value, out Character? grandparent) && grandparent.IsAlive)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Pasa a criarse con su familia o en una residencia (jugador.criarse_con): cuando un niño se
        /// queda sin papás que lo cuiden, el juez de familia lo deja con sus abuelos o tíos (familia
        /// de acogida extensa) o, si no hay familia, en una residencia.
        /// </summary>
        public static void RaiseBy(Character child, string key)
        {
            switch (key)
            {
                case BirthFamilyDefinition.Relatives:
                    child.Upbringing = Upbringing.Relatives;
                    break;
                case BirthFamilyDefinition.Residence:
                    child.Upbringing = Upbringing.Residence;
                    break;
                default:
                    throw new ArgumentException($"criarse_con('{key}'): debe ser '{BirthFamilyDefinition.Relatives}' o '{BirthFamilyDefinition.Residence}'.", nameof(key));
            }
        }

        /// <summary>Edad mínima y máxima (en años) que tenía la pareja nueva cuando nacieron sus hijos de antes.</summary>
        public const int StepChildParentAgeMin = 20;

        /// <summary>Edad máxima de la pareja al tener sus hijos de antes.</summary>
        public const int StepChildParentAgeMax = 35;

        /// <summary>
        /// La pareja nueva de tu mamá o tu papá trae hijos de antes (tus hermanastros), con la
        /// probabilidad de "pareja_con_hijos" del país. Son hijos solo de esa pareja (su otro papá o
        /// mamá no está en el mundo), llevan su apellido y viven en su ciudad. Devuelve cuántos llegaron.
        /// </summary>
        public static int CreateStepChildren(World world, ContentDatabase content, Character partner)
        {
            if (partner.Residence == null)
            {
                return 0;
            }

            CountryDefinition country = content.GetCountry(partner.Residence.CountryId);
            BirthFamilyDefinition? data = country.BirthFamily;
            GameRandom random = world.Random.Fork($"mundo.hermanastros.{partner.Id}");
            if (data == null || !random.Chance(data.PartnerWithChildren))
            {
                return 0;
            }

            int count = data.PartnerChildren.Count == 0 ? 1 : random.PickWeightedIndex(data.PartnerChildren) + 1;
            int partnerAge = partner.AgeInYears(world.Date);
            int created = 0;
            for (int i = 0; i < count; i++)
            {
                int age = partnerAge - random.NextInt(StepChildParentAgeMin, StepChildParentAgeMax + 1);
                if (age < 0)
                {
                    continue;
                }

                Sex sex = WorldFactory.RandomSex(random);
                Personality personality = Personality.Inherit(partner.Personality, null, random);
                string lastName = WorldFactory.Surnames(country, partner.LastName.Split(' ')[0], random.Pick(country.Names.Surnames));
                Character child = WorldFactory.NewPerson(world, random, random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male),
                    lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random), personality);
                if (partner.Sex == Sex.Female)
                {
                    child.MotherId = partner.Id;
                }
                else
                {
                    child.FatherId = partner.Id;
                }

                child.Residence = partner.Residence;
                child.HouseholdLevel = partner.HouseholdLevel;
                Diversity.AssignAtBirth(child, country, random);
                world.AddCharacter(child);
                created++;
            }

            return created;
        }

        /// <summary>
        /// Tus hermanastros (jugador.hermanastro): los hijos de la pareja de tu mamá o tu papá
        /// (cuando esa pareja no es tu otro papá), que no son hijos de tus papás; del mayor al menor.
        /// </summary>
        public static IReadOnlyList<Character> StepSiblings(World world, Character child)
        {
            var own = new HashSet<int?> { child.MotherId, child.FatherId, child.SecondParentId };
            own.Remove(null);
            var found = new List<Character>();
            foreach (int? parentId in new[] { child.MotherId, child.FatherId, child.SecondParentId })
            {
                if (!parentId.HasValue || !world.TryGetCharacter(parentId.Value, out Character? parent) || !parent.IsAlive
                    || !parent.PartnerId.HasValue || own.Contains(parent.PartnerId))
                {
                    continue;
                }

                foreach (Character step in world.ChildrenOf(parent.PartnerId.Value))
                {
                    if (step.Id != child.Id && !own.Contains(step.MotherId) && !own.Contains(step.FatherId) && !own.Contains(step.SecondParentId) && found.All(f => f.Id != step.Id))
                    {
                        found.Add(step);
                    }
                }
            }

            return found.OrderBy(c => c.BirthDate.TotalWeeks).ToList();
        }

        /// <summary>
        /// Crea a la mamá y al papá de <paramref name="parent"/>, de la edad que tendrían según
        /// las edades reales de las madres del país, y los une como pareja. En los países de dos
        /// apellidos, el primero viene del abuelo y el segundo de la abuela.
        /// </summary>
        private static (Character Grandmother, Character Grandfather) CreateGrandparents(World world, CountryDefinition country, Character parent, GameRandom random)
        {
            int parentAge = parent.AgeInYears(world.Date);
            int grandmotherAge = parentAge + ((random.NextInt(country.MotherAgeMin, country.MotherAgeMax + 1) + random.NextInt(country.MotherAgeMin, country.MotherAgeMax + 1)) / 2);
            int grandfatherAge = grandmotherAge + random.NextInt(-3, 8);
            // El mundo tiene WorldFactory.HistoryYears años de pasado: nadie nace antes.
            grandmotherAge = Math.Min(grandmotherAge, WorldFactory.HistoryYears - 1);
            grandfatherAge = Math.Min(grandfatherAge, WorldFactory.HistoryYears - 1);
            string[] surnames = parent.LastName.Split(' ');
            string fromGrandfather = surnames[0];
            string fromGrandmother = country.TwoSurnames && surnames.Length > 1 ? surnames[1] : random.Pick(country.Names.Surnames);

            Character grandmother = WorldFactory.NewPerson(world, random, random.Pick(country.Names.Female),
                WorldFactory.Surnames(country, fromGrandmother, random.Pick(country.Names.Surnames)), Sex.Female,
                WorldFactory.BirthDateForAge(world.Date, grandmotherAge, random));
            Character grandfather = WorldFactory.NewPerson(world, random, random.Pick(country.Names.Male),
                WorldFactory.Surnames(country, fromGrandfather, random.Pick(country.Names.Surnames)), Sex.Male,
                WorldFactory.BirthDateForAge(world.Date, grandfatherAge, random));
            foreach (Character grandparent in new[] { grandmother, grandfather })
            {
                grandparent.Residence = parent.Residence;
                grandparent.HouseholdLevel = parent.HouseholdLevel;
                Diversity.AssignToBirthParent(grandparent, country, random);
                world.AddCharacter(grandparent);
            }

            grandmother.PartnerId = grandfather.Id;
            grandfather.PartnerId = grandmother.Id;
            parent.MotherId = grandmother.Id;
            parent.FatherId = grandfather.Id;
            return (grandmother, grandfather);
        }

        /// <summary>
        /// Crea a los hermanos mayores: hijos de la misma mamá (y del mismo papá, si se conoce),
        /// cada uno nacido entre "anos_entre_hermanos_min" y "_max" años antes que el siguiente.
        /// No nace ninguno antes de que su mamá tuviera la edad mínima de las madres del país:
        /// una mamá muy joven tiene menos hijos mayores.
        /// </summary>
        private static void CreateOlderSiblings(World world, CountryDefinition country, Character player, Character mother, Character? father, int count, GameRandom random)
        {
            BirthFamilyDefinition? data = country.BirthFamily;
            if (data == null || count == 0)
            {
                return;
            }

            GameDate birth = player.BirthDate;
            for (int i = 0; i < count; i++)
            {
                int gapWeeks = (random.NextInt(data.SiblingGapMin, data.SiblingGapMax + 1) * GameDate.WeeksPerYear) + random.NextInt(GameDate.WeeksPerYear);
                int siblingWeeks = birth.TotalWeeks - gapWeeks;
                int motherAgeThen = (siblingWeeks - mother.BirthDate.TotalWeeks) / GameDate.WeeksPerYear;
                if (siblingWeeks < 0 || motherAgeThen < country.MotherAgeMin)
                {
                    return;
                }

                var siblingBirth = new GameDate(siblingWeeks);

                birth = siblingBirth;
                Sex sex = WorldFactory.RandomSex(random);
                Personality personality = Personality.Inherit(mother.Personality, father?.Personality, random);
                Character sibling = WorldFactory.NewPerson(world, random, random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male),
                    player.LastName, sex, birth, personality);
                sibling.MotherId = mother.Id;
                sibling.FatherId = father?.Id;
                sibling.Residence = player.Residence;
                sibling.HouseholdLevel = player.HouseholdLevel;
                sibling.LivesWithId = player.LivesWithId;
                sibling.Upbringing = player.Upbringing;
                Diversity.AssignAtBirth(sibling, country, random);
                world.AddCharacter(sibling);
            }
        }
    }
}
