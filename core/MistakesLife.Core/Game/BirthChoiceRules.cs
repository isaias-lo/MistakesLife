using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Game
{
    /// <summary>
    /// "Crear tu vida" (P4c): la ficha parte llena al azar, como nacería cualquiera, y el jugador
    /// cambia lo que quiera eligiendo de una lista o tirando el dado de una fila. El dado usa los
    /// mismos datos reales que Al azar (los nacimientos de cada comuna, los nombres del país, con
    /// quién nacen los niños). La clase social no se elige: sale de la comuna.
    /// </summary>
    public static class BirthChoiceRules
    {
        /// <summary>Una ficha llena al azar (el país, mitad y mitad como en Al azar).</summary>
        public static BirthChoice Roll(ContentDatabase content, ulong seed)
        {
            var choice = new BirthChoice { CountryId = BirthLottery.PickCountry(content, seed) ?? content.Countries.First(c => c.BirthWeight > 0).Id };
            GameRandom random = new GameRandom(seed).Fork("crear_tu_vida");
            foreach (BirthField field in new[] { BirthField.City, BirthField.Sex, BirthField.Family })
            {
                choice = Reroll(content, choice, field, random.Fork(field.ToString()));
            }

            return choice;
        }

        /// <summary>
        /// El dado de una fila: otro valor al azar con sus datos reales. Lo que depende de esa fila
        /// también se tira (otro país cambia la ciudad, la comuna y el nombre; otra ciudad, la comuna;
        /// otro sexo, el nombre).
        /// </summary>
        public static BirthChoice Reroll(ContentDatabase content, BirthChoice choice, BirthField field, ulong seed) =>
            Reroll(content, choice, field, new GameRandom(seed).Fork("crear_tu_vida." + field));

        /// <summary>Lo que se puede elegir en una fila, como (valor, texto para mostrar).</summary>
        public static IReadOnlyList<(string Value, string Label)> Options(ContentDatabase content, BirthChoice choice, BirthField field)
        {
            CountryDefinition country = content.GetCountry(choice.CountryId!);
            switch (field)
            {
                case BirthField.Country:
                    return Countries(content).Select(c => (c.Id, content.Text(c.Id))).ToList();
                case BirthField.City:
                    return BirthCities(country).Select(c => (c.Id, content.Text(c.Id))).ToList();
                case BirthField.Commune:
                    return BirthCommunes(City(country, choice)).Select(c => (c.Id, content.Text(c.Id))).ToList();
                case BirthField.Name:
                    return Names(country, choice.Sex ?? Sex.Female).OrderBy(n => n, StringComparer.CurrentCulture).Select(n => (n, n)).ToList();
                case BirthField.Sex:
                    return new List<(string, string)> { (Sex.Female.ToString(), content.Text("ui.crear.mujer")), (Sex.Male.ToString(), content.Text("ui.crear.hombre")) };
                default:
                    return Homes(country).Select(h => (h, content.Text("ui.crear.familia." + h))).ToList();
            }
        }

        /// <summary>Elige un valor de la lista de una fila; lo que depende de ella vuelve a salir al azar.</summary>
        public static BirthChoice Pick(ContentDatabase content, BirthChoice choice, BirthField field, string value, ulong seed)
        {
            if (!Options(content, choice, field).Any(o => o.Value == value))
            {
                throw new ArgumentException($"\"{value}\" no se puede elegir en {field}.", nameof(value));
            }

            BirthChoice next = choice.Copy();
            GameRandom random = new GameRandom(seed).Fork("crear_tu_vida.elegir." + field);
            switch (field)
            {
                case BirthField.Country:
                    next.CountryId = value;
                    return Reroll(content, next, BirthField.City, random);
                case BirthField.City:
                    next.CityId = value;
                    return Reroll(content, next, BirthField.Commune, random);
                case BirthField.Commune:
                    next.CommuneId = value;
                    return next;
                case BirthField.Name:
                    next.FirstName = value;
                    return next;
                case BirthField.Sex:
                    Sex sex = (Sex)Enum.Parse(typeof(Sex), value);
                    if (next.Sex == sex)
                    {
                        return next;
                    }

                    next.Sex = sex;
                    return Reroll(content, next, BirthField.Name, random);
                default:
                    next.Home = value;
                    return next;
            }
        }

        /// <summary>Las filas de la ficha, con sus textos.</summary>
        public static IReadOnlyList<BirthFieldView> View(ContentDatabase content, BirthChoice choice)
        {
            CountryDefinition country = content.GetCountry(choice.CountryId!);
            CommuneDefinition commune = City(country, choice).Communes.Single(c => c.Id == choice.CommuneId);
            string lowest = content.Text(ClassKey(commune.HouseholdLevelMin));
            string highest = content.Text(ClassKey(commune.HouseholdLevelMax));
            string homes = lowest == highest
                ? string.Format(System.Globalization.CultureInfo.InvariantCulture, content.Text("ui.crear.nota.hogar_uno"), lowest)
                : string.Format(System.Globalization.CultureInfo.InvariantCulture, content.Text("ui.crear.nota.hogares"), lowest, highest);
            return new List<BirthFieldView>
            {
                new BirthFieldView(BirthField.Country, content.Text("ui.nacer.fila.pais"), content.Text(country.Id), string.Empty),
                new BirthFieldView(BirthField.City, content.Text("ui.crear.ciudad"), content.Text(choice.CityId!), string.Empty),
                new BirthFieldView(BirthField.Commune, content.Text("ui.nacer.fila.comuna"), content.Text(commune.Id), homes),
                new BirthFieldView(BirthField.Name, content.Text("ui.nacer.fila.nombre"), choice.FirstName!, content.Text("ui.crear.nota.apellidos")),
                new BirthFieldView(BirthField.Sex, content.Text("ui.crear.sexo"), content.Text(choice.Sex == Sex.Male ? "ui.crear.hombre" : "ui.crear.mujer"), string.Empty),
                new BirthFieldView(BirthField.Family, content.Text("ui.nacer.fila.familia"), content.Text("ui.crear.familia." + choice.Home), content.Text("ui.crear.nota.familia")),
            };
        }

        private static BirthChoice Reroll(ContentDatabase content, BirthChoice choice, BirthField field, GameRandom random)
        {
            BirthChoice next = choice.Copy();
            CountryDefinition country = content.GetCountry(next.CountryId!);
            switch (field)
            {
                case BirthField.Country:
                    List<CountryDefinition> others = Countries(content).Where(c => c.Id != next.CountryId).ToList();
                    next.CountryId = others.Count == 0 ? next.CountryId : random.Pick(others).Id;
                    return Reroll(content, next, BirthField.City, random.Fork("pais"));
                case BirthField.City:
                    List<CityDefinition> cities = BirthCities(country);
                    next.CityId = cities[random.PickWeightedIndex(cities.Select(c => c.BirthWeight).ToList())].Id;
                    next = Reroll(content, next, BirthField.Commune, random.Fork("ciudad"));
                    return next.Sex == null ? next : Reroll(content, next, BirthField.Name, random.Fork("nombre"));
                case BirthField.Commune:
                    List<CommuneDefinition> communes = BirthCommunes(City(country, next));
                    next.CommuneId = communes[random.PickWeightedIndex(communes.Select(c => c.BirthWeight).ToList())].Id;
                    return next;
                case BirthField.Name:
                    next.FirstName = random.Pick(Names(country, next.Sex ?? Sex.Female));
                    return next;
                case BirthField.Sex:
                    next.Sex = random.Chance(0.5) ? Sex.Female : Sex.Male;
                    return Reroll(content, next, BirthField.Name, random.Fork("nombre"));
                default:
                    List<string> homes = Homes(country);
                    BirthFamilyDefinition? data = country.BirthFamily;
                    next.Home = data == null
                        ? BirthFamilyDefinition.Both
                        : homes[random.PickWeightedIndex(homes.Select(h => data.Homes.TryGetValue(h, out int w) ? w : 0).ToList())];
                    return next;
            }
        }

        private static string ClassKey(int householdLevel) =>
            LifePresenter.HomeLevelKey(householdLevel).Replace("ui.hogar.", "ui.crear.clase.");

        private static List<CountryDefinition> Countries(ContentDatabase content) =>
            content.Countries.Where(c => c.PlayerLottery).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();

        private static List<CityDefinition> BirthCities(CountryDefinition country) =>
            country.Cities.Where(c => c.BirthWeight > 0 && c.Communes.Any(m => m.BirthWeight > 0)).ToList();

        private static CityDefinition City(CountryDefinition country, BirthChoice choice) =>
            country.Cities.Single(c => c.Id == choice.CityId);

        private static List<CommuneDefinition> BirthCommunes(CityDefinition city) =>
            city.Communes.Where(c => c.BirthWeight > 0).ToList();

        private static IReadOnlyList<string> Names(CountryDefinition country, Sex sex) =>
            sex == Sex.Male ? country.Names.Male : country.Names.Female;

        /// <summary>Las formas de nacer que existen en el país (las que tienen peso en sus datos).</summary>
        private static List<string> Homes(CountryDefinition country) =>
            country.BirthFamily == null
                ? new List<string> { BirthFamilyDefinition.Both }
                : BirthFamilyDefinition.HomeKeys.Where(h => country.BirthFamily.Homes.TryGetValue(h, out int w) && w > 0).ToList();
    }
}
