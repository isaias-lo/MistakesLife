using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Crear tu vida (P4c): la ficha con un dado por fila y nacer con lo elegido.</summary>
    public class CreateLifeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        [Fact]
        public void FichaAlAzar_TraeTodoLleno()
        {
            BirthChoice choice = BirthChoiceRules.Roll(Content, 11);

            Assert.NotNull(choice.CountryId);
            Assert.NotNull(choice.CityId);
            Assert.NotNull(choice.CommuneId);
            Assert.NotNull(choice.FirstName);
            Assert.NotNull(choice.Sex);
            Assert.Contains(choice.Home, BirthFamilyDefinition.HomeKeys);
        }

        [Fact]
        public void Nacer_ConLoElegido_NaceAsi()
        {
            var choice = new BirthChoice
            {
                CountryId = "pais.chile", CityId = "ciudad.santiago", CommuneId = "comuna.las_condes",
                FirstName = "Josefa", Sex = Sex.Female, Home = BirthFamilyDefinition.MotherOnly,
            };

            World world = new LifeSession(Content, 5, choice).World;

            Assert.Equal("comuna.las_condes", world.Player.Residence!.CommuneId);
            Assert.Equal("Josefa", world.Player.FirstName);
            Assert.Equal(Sex.Female, world.Player.Sex);
            Assert.Equal(world.Player.MotherId, world.Player.LivesWithId);
        }

        [Fact]
        public void Nacer_LaClaseSocial_SaleDeLaComuna()
        {
            CommuneDefinition lasCondes = Content.GetCountry("pais.chile").Cities.Single().Communes.Single(c => c.Id == "comuna.las_condes");

            for (ulong seed = 1; seed <= 20; seed++)
            {
                var choice = new BirthChoice { CountryId = "pais.chile", CityId = "ciudad.santiago", CommuneId = "comuna.las_condes" };
                int level = new LifeSession(Content, seed, choice).World.Player.HouseholdLevel;
                Assert.InRange(level, lasCondes.HouseholdLevelMin, lasCondes.HouseholdLevelMax);
            }
        }

        [Fact]
        public void SinElegirNada_EsLaMismaVidaQueAlAzarEnEsePais()
        {
            World chosen = WorldFactory.CreateNewLife(77, Content, new BirthChoice { CountryId = "pais.chile" });
            World plain = WorldFactory.CreateNewLife(77, Content, "pais.chile");

            Assert.Equal(plain.Player.FirstName, chosen.Player.FirstName);
            Assert.Equal(plain.Player.Residence!.CommuneId, chosen.Player.Residence!.CommuneId);
        }

        [Fact]
        public void DadoDelPais_CambiaPaisCiudadComunaYNombre()
        {
            BirthChoice chile = BirthChoiceRules.Pick(Content, BirthChoiceRules.Roll(Content, 3), BirthField.Country, "pais.chile", 1);

            BirthChoice other = BirthChoiceRules.Reroll(Content, chile, BirthField.Country, 9);

            Assert.Equal("pais.argentina", other.CountryId);
            Assert.Equal("ciudad.buenos_aires", other.CityId);
            Assert.Contains(other.CommuneId, Content.GetCountry("pais.argentina").Cities.Single().Communes.Select(c => c.Id));
            Assert.Contains(other.FirstName, other.Sex == Sex.Male ? Content.GetCountry("pais.argentina").Names.Male : Content.GetCountry("pais.argentina").Names.Female);
        }

        [Fact]
        public void ElegirOtroSexo_CambiaElNombreAUnoDeEseSexo()
        {
            BirthChoice choice = BirthChoiceRules.Pick(Content, BirthChoiceRules.Roll(Content, 4), BirthField.Sex, "Female", 1);

            BirthChoice man = BirthChoiceRules.Pick(Content, choice, BirthField.Sex, "Male", 2);

            Assert.Equal(Sex.Male, man.Sex);
            Assert.Contains(man.FirstName, Content.GetCountry(man.CountryId!).Names.Male);
        }

        [Fact]
        public void Opciones_SoloComunasDondeSeNace_YFormasDeNacerDelPais()
        {
            BirthChoice choice = BirthChoiceRules.Pick(Content, BirthChoiceRules.Roll(Content, 6), BirthField.Country, "pais.chile", 1);

            var communes = BirthChoiceRules.Options(Content, choice, BirthField.Commune).Select(o => o.Value).ToList();
            var homes = BirthChoiceRules.Options(Content, choice, BirthField.Family).Select(o => o.Value).ToList();

            Assert.Equal(4, communes.Count);
            Assert.Contains(BirthFamilyDefinition.Residence, homes);
            Assert.Throws<System.ArgumentException>(() => BirthChoiceRules.Pick(Content, choice, BirthField.Commune, "comuna.inventada", 1));
        }

        [Fact]
        public void Ficha_MuestraSusSeisFilas_YLaClaseSegunLaComuna()
        {
            BirthChoice choice = BirthChoiceRules.Pick(Content, BirthChoiceRules.Roll(Content, 8), BirthField.Country, "pais.chile", 1);
            choice = BirthChoiceRules.Pick(Content, choice, BirthField.Commune, "comuna.la_pintana", 1);

            var rows = BirthChoiceRules.View(Content, choice);

            Assert.Equal(6, rows.Count);
            Assert.Equal("La Pintana", rows[2].Value);
            Assert.StartsWith("Según la comuna", rows[2].Note);
        }
    }
}
