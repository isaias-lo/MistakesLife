using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Argentina le quita ceros al peso cuando los precios crecen demasiado (como en 1970, 1983, 1985 y 1992).</summary>
    public class CurrencyReformTests
    {
        private const string Line = "diario.argentina.quitan_ceros";

        private static InflationDefinition Inflation(string country) => RepoPacks.Content.GetCountry(country).Economy!.Inflation;

        /// <summary>Una vida nueva en Argentina con los precios en ese índice y esa plata.</summary>
        private static LifePresenter Life(double index, decimal money)
        {
            var session = new LifeSession(RepoPacks.Content, 3, "pais.argentina");
            JObject save = JObject.Parse(session.SaveToText());
            foreach (JToken economy in save.SelectTokens("$..economies[*]"))
            {
                economy["priceIndex"] = index;
                economy["indexHistory"] = new JArray();
            }

            var life = new LifePresenter(LifeSession.Load(RepoPacks.Content, save.ToString()));
            World world = life.Session.World;
            world.Player.Move(world.Date, "movimiento.prueba", money - world.Player.Money);
            return life;
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(99.9, 1)]
        [InlineData(100, 1000)]
        [InlineData(99999, 1000)]
        [InlineData(100000, 1000000)]
        public void Argentina_AlSubirCienVecesLosPrecios_LeQuitaTresCerosAlPeso(double index, int divisor)
        {
            Assert.Equal(divisor, CurrencyRules.Divisor(Inflation("pais.argentina"), index));
        }

        [Fact]
        public void Chile_NuncaLeQuitaCerosAlPeso()
        {
            Assert.Equal(1m, CurrencyRules.Divisor(Inflation("pais.chile"), 1e9));
        }

        [Theory]
        [InlineData(99, "$45.000.000")]
        [InlineData(150, "$45.000")]
        public void LaPlata_SeEscribeEnLaMonedaDelMomento_SinCambiarPorDentro(double index, string label)
        {
            LifePresenter life = Life(index, 45000000);

            Assert.Equal(label, life.MoneyText(life.Session.World.Player.Money));
            Assert.Equal(45000000, life.Session.World.Player.Money);
        }

        [Fact]
        public void CuandoLeQuitanCeros_ElJugadorLoLeeEnSuDiario_UnaSolaVez()
        {
            LifePresenter life = Life(99.9, 0);
            World world = life.Session.World;

            new WeekCycle().Register(new EconomySystem(RepoPacks.Content)).AdvanceWeeks(world, GameDate.WeeksPerYear);

            Assert.Single(world.Journal, e => e.CharacterId == world.PlayerId && e.TextKey == Line);
        }

        [Fact]
        public void HeredarUnaCasa_ConPreciosCienMillonesDeVecesMasAltos_NoCierraElJuego()
        {
            World world = Life(1e8, 0).Session.World;
            new WeekCycle().AdvanceWeeks(world, 25 * GameDate.WeeksPerYear);
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            world.AddCharacter(new Character(world.NextCharacterId(), "Ana", "Prueba", Sex.Female, world.Player.BirthDate.AddWeeks(-3 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother.Id });
            mother.SetFlag(InheritanceSettlement.OwnsHomeFlag);
            mother.Money = 30000000000000000m;
            mother.Die(world.Date);

            InheritanceSettlement.Settle(world, RepoPacks.Content, mother);

            InheritanceRecord record = world.Player.Inheritances[world.Player.Inheritances.Count - 1];
            Assert.True(record.HomeShare > 0);
            Assert.True(record.HomeShare < record.YourShare);
        }

        [Fact]
        public void Argentina_EnOchentaAnios_LosPreciosSiempreCabenEnLaPantalla()
        {
            InflationDefinition inflation = Inflation("pais.argentina");
            WeekCycle cycle = new WeekCycle().Register(new EconomySystem(RepoPacks.Content));
            for (ulong seed = 1; seed <= 10; seed++)
            {
                World world = new LifeSession(RepoPacks.Content, seed, "pais.argentina").World;
                for (int week = 0; week < GameDate.WeeksPerYear * 80; week += 4)
                {
                    cycle.AdvanceWeeks(world, 4);
                    double index = world.EconomyOf("pais.argentina")!.PriceIndex;

                    // Entre un décimo y cien veces los precios de hoy: ni "$0" ni billones.
                    Assert.InRange(index / (double)CurrencyRules.Divisor(inflation, index), 0.0999, 100);
                }
            }
        }

        [Fact]
        public void QuitarCeros_ConDatosImposibles_EsUnErrorDeContenido()
        {
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson.TrimEnd().TrimEnd('}')
                + @", ""economia"": { ""inflacion"": { ""regimen_inicial"": ""economia.inflacion.estable"",
                ""quitar_ceros"": { ""ceros"": 0, ""al_llegar"": 1, ""diario"": ""diario.x"" },
                ""regimenes"": [ { ""id"": ""economia.inflacion.estable"", ""anual_min"": 0.03, ""anual_max"": 0.03 } ] } } }");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("al_llegar"));
        }
    }
}
