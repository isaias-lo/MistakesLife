using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Worlds
{
    /// <summary>Crea un mundo nuevo con un recién nacido como jugador.</summary>
    public static class WorldFactory
    {
        /// <summary>
        /// Años de "pasado" antes del nacimiento del jugador, para que existan
        /// sus padres y, más adelante, sus abuelos e historia del país.
        /// </summary>
        public const int HistoryYears = 80;

        /// <summary>
        /// Vida mínima, sin país ni familia (útil para pruebas del núcleo).
        /// </summary>
        public static World CreateNewLife(ulong seed)
        {
            var world = new World(seed);
            GameRandom random = world.Random.Fork("mundo.nacimiento");
            Character player = NewPerson(world, random, "nombre.pendiente", "apellido.pendiente", RandomSex(random), world.Date);
            world.AddCharacter(player);
            world.SetPlayer(player.Id);
            world.WriteJournal(player.Id, "diario.nacimiento");
            return world;
        }

        /// <summary>
        /// Vida completa: país, ciudad y comuna al azar según los paquetes,
        /// con madre y padre, nombres del país y el nivel del hogar.
        /// </summary>
        public static World CreateNewLife(ulong seed, ContentDatabase content) => CreateNewLife(seed, content, (string?)null);

        /// <summary>
        /// Vida completa en un país elegido (por ejemplo, si el jugador elige dónde
        /// nacer). Con null, el país sale al azar según peso_nacimiento; un país con
        /// peso 0 solo se elige así, a propósito.
        /// </summary>
        public static World CreateNewLife(ulong seed, ContentDatabase content, string? countryId) =>
            CreateNewLife(seed, content, new BirthChoice { CountryId = countryId });

        /// <summary>
        /// Vida completa con lo que el jugador fijó en "Crear tu vida" (P4c); lo que queda en null
        /// sale al azar igual que en <see cref="CreateNewLife(ulong, ContentDatabase, string?)"/>.
        /// </summary>
        public static World CreateNewLife(ulong seed, ContentDatabase content, BirthChoice choice)
        {
            if (choice == null)
            {
                throw new ArgumentNullException(nameof(choice));
            }

            string? countryId = choice.CountryId;
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            List<CountryDefinition> countries = countryId == null
                ? content.Countries.Where(c => c.BirthWeight > 0).ToList()
                : new List<CountryDefinition> { content.GetCountry(countryId) };
            if (countries.Count == 0)
            {
                throw new InvalidOperationException("No hay ningún paquete de país cargado donde se pueda nacer.");
            }

            var world = new World(seed, new GameDate(HistoryYears * GameDate.WeeksPerYear));
            GameRandom random = world.Random.Fork("mundo.nacimiento");

            // Dónde nace.
            CountryDefinition country = countries[random.PickWeightedIndex(countries.Select(c => Math.Max(1, c.BirthWeight)).ToList())];
            CityDefinition city = choice.CityId != null
                ? country.Cities.Single(c => c.Id == choice.CityId)
                : country.Cities[random.PickWeightedIndex(country.Cities.Select(c => c.BirthWeight).ToList())];
            // Solo las comunas donde se nace (las nuevas de Dónde vives pueden tener peso 0 hasta que su barrio esté listo).
            List<CommuneDefinition> birthCommunes = city.Communes.Where(c => c.BirthWeight > 0).ToList();
            CommuneDefinition commune = choice.CommuneId != null
                ? city.Communes.Single(c => c.Id == choice.CommuneId)
                : birthCommunes[random.PickWeightedIndex(birthCommunes.Select(c => c.BirthWeight).ToList())];
            var residence = new Residence(country.Id, city.Id, commune.Id);
            int householdLevel = random.NextInt(commune.HouseholdLevelMin, commune.HouseholdLevelMax + 1);

            // Madre y padre.
            int motherAge = (random.NextInt(country.MotherAgeMin, country.MotherAgeMax + 1) + random.NextInt(country.MotherAgeMin, country.MotherAgeMax + 1)) / 2;
            int fatherAge = Math.Max(country.MotherAgeMin, motherAge + random.NextInt(-3, 8));
            string fatherSurname = random.Pick(country.Names.Surnames);
            string motherSurname = random.Pick(country.Names.Surnames);
            string motherSecond = random.Pick(country.Names.Surnames);
            string fatherSecond = random.Pick(country.Names.Surnames);

            // Con quién nace (ver Life.BirthFamilyRules): con su propio azar, para no mover el resto.
            GameRandom familyRandom = world.Random.Fork("mundo.familia_al_nacer");
            Life.BirthStart start = Life.BirthFamilyRules.Choose(country.BirthFamily, familyRandom, choice.Home);

            Character mother = NewPerson(world, random, random.Pick(country.Names.Female), Surnames(country, motherSurname, motherSecond), Sex.Female, BirthDateForAge(world.Date, motherAge, random));
            Character father = NewPerson(world, random, random.Pick(country.Names.Male), Surnames(country, fatherSurname, fatherSecond), Sex.Male, BirthDateForAge(world.Date, fatherAge, random));
            // Un papá que no lo reconoce no queda en su vida: no entra al mundo.
            Character[] parents = start.FatherKnown ? new[] { mother, father } : new[] { mother };
            foreach (Character parent in parents)
            {
                parent.Residence = residence;
                parent.HouseholdLevel = householdLevel;
                Life.Diversity.AssignToBirthParent(parent, country, random);
                world.AddCharacter(parent);
            }

            // El jugador. Sin papá reconocido lleva los apellidos de su mamá.
            Sex sex = choice.Sex ?? RandomSex(random);
            string firstName = choice.FirstName ?? random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = start.FatherKnown ? Surnames(country, fatherSurname, motherSurname) : mother.LastName;
            Character player = NewPerson(world, random, firstName, lastName, sex, world.Date);
            player.MotherId = mother.Id;
            player.FatherId = start.FatherKnown ? father.Id : (int?)null;
            player.Residence = residence;
            player.HouseholdLevel = householdLevel;
            Life.Diversity.AssignAtBirth(player, country, random);
            world.AddCharacter(player);
            world.SetPlayer(player.Id);
            Life.BirthFamilyRules.Arrange(world, country, player, mother, start.FatherKnown ? father : null, start, familyRandom);
            world.WriteJournal(player.Id, "diario.nacimiento");
            return world;
        }

        internal static string Surnames(CountryDefinition country, string first, string second) =>
            country.TwoSurnames ? first + " " + second : first;

        internal static GameDate BirthDateForAge(GameDate today, int ageInYears, GameRandom random) =>
            new GameDate(today.TotalWeeks - (ageInYears * GameDate.WeeksPerYear) - random.NextInt(GameDate.WeeksPerYear));

        internal static Sex RandomSex(GameRandom random) => random.Chance(0.5) ? Sex.Female : Sex.Male;

        internal static Character NewPerson(World world, GameRandom random, string firstName, string lastName, Sex sex, GameDate birthDate) =>
            NewPerson(world, random, firstName, lastName, sex, birthDate, Personality.Random(random));

        internal static Character NewPerson(World world, GameRandom random, string firstName, string lastName, Sex sex, GameDate birthDate, Personality personality) =>
            new Character(
                world.NextCharacterId(),
                firstName,
                lastName,
                sex,
                birthDate,
                personality,
                new Stats(
                    health: random.NextInt(70, 101),
                    happiness: random.NextInt(60, 101),
                    smarts: random.NextInt(30, 71)));
    }
}
