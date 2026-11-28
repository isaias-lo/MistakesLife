using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D6-3: cada gasto del mes que elige el jugador, además de su precio, le da y le quita algo
    /// mientras lo paga ("qué ganas y qué pierdes"): cuidar la luz y el gas deja pasar frío en
    /// invierno, darse gustos sube el ánimo y acerca a las amistades.
    /// </summary>
    public class HouseholdChoiceTests
    {
        /// <summary>País de prueba: luz y gas (cuidando, con frío en invierno), gastos personales y el súper.</summary>
        private static ContentDatabase Content(string cuidando = @"""aporta"": { ""energia"": -3, ""salud"": -1 }, ""meses"": [6, 7, 8]")
        {
            string economy = @", ""economia"": {
              ""inflacion"": { ""regimen_inicial"": ""economia.inflacion.cero"",
                ""regimenes"": [ { ""id"": ""economia.inflacion.cero"", ""anual_min"": 0, ""anual_max"": 0 } ] },
              ""supermercado"": { ""compras"": [
                { ""id"": ""compra.justa"", ""costo_persona"": 70000, ""aporta"": { ""salud"": -2 } },
                { ""id"": ""compra.basica"", ""costo_persona"": 90000 } ] },
              ""servicios"": [
                { ""id"": ""servicio.cuentas"", ""condiciones"": ""jugador.tiene('vive_independiente')"", ""opciones"": [
                  { ""id"": ""servicio.cuentas.cuidando"", ""precio"": 90000, " + cuidando + @" },
                  { ""id"": ""servicio.cuentas.normal"", ""precio"": 130000 } ] },
                { ""id"": ""servicio.personales"", ""opciones"": [
                  { ""id"": ""servicio.personales.austero"", ""precio"": 40000, ""aporta"": { ""animo"": -2, ""carino"": -1 } },
                  { ""id"": ""servicio.personales.gustos"", ""precio"": 160000, ""aporta"": { ""animo"": 2, ""carino"": 1 } } ] } ],
              ""gastos"": { ""edad_desde"": 0, ""categorias"": [] } } }";
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson.TrimEnd().TrimEnd('}') + economy);
            return content.Build();
        }

        private static void Run(World world, ContentDatabase content, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, content, world.Player, null, readOnly: false));

        /// <summary>Avanza (sin sistemas) hasta la primera semana de ese mes.</summary>
        private static void GoToMonth(World world, int month)
        {
            var cycle = new WeekCycle();
            int guard = 0;
            while (world.Date.Month != month && guard++ < 60)
            {
                cycle.AdvanceWeeks(world, 1);
            }
        }

        [Fact]
        public void CuidarLaLuzYElGas_EnInvierno_BajaLaEnergiaYLaSalud_PeroNoEnVerano()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            world.Player.SetFlag(HousingRules.LivesOnOwnFlag);
            Run(world, content, "jugador.contratar('servicio.cuentas.cuidando')");

            GoToMonth(world, 1);
            Assert.Equal(0, HouseholdChoiceRules.Total(world, content, world.Player, "energia"));

            GoToMonth(world, 7);
            Assert.Equal(-3, HouseholdChoiceRules.Total(world, content, world.Player, "energia"));
            Assert.Equal(-1, HouseholdChoiceRules.Total(world, content, world.Player, "salud"));
        }

        [Fact]
        public void PasarFrioEnInvierno_BajaLaEnergiaHaciaLaQueLleva()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            world.Player.SetFlag(HousingRules.LivesOnOwnFlag);
            GoToMonth(world, 7);
            Run(world, content, "jugador.contratar('servicio.cuentas.normal')");
            int warm = EnergyRules.Target(world, content, world.Player);

            Run(world, content, "jugador.contratar('servicio.cuentas.cuidando')");

            Assert.Equal(warm - 3, EnergyRules.Target(world, content, world.Player));
        }

        [Fact]
        public void UnServicioQueNoSeCobra_NoDaNiQuitaNada()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            GoToMonth(world, 7);
            Run(world, content, "jugador.contratar('servicio.cuentas.cuidando')");

            // Sin vivir solo, las cuentas de la casa no las paga él: no pasa frío por cuidarlas.
            Assert.Equal(0, HouseholdChoiceRules.Total(world, content, world.Player, "energia"));
        }

        [Fact]
        public void LosGastosPersonales_MuevenElAnimoYElCarinoConLasAmistades()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;

            Run(world, content, "jugador.contratar('servicio.personales.austero')");
            Assert.Equal(-2, HouseholdChoiceRules.Total(world, content, world.Player, "animo"));
            Assert.Equal(-1, HouseholdChoiceRules.Total(world, content, world.Player, "carino"));

            Run(world, content, "jugador.contratar('servicio.personales.gustos')");
            Assert.Equal(2, HouseholdChoiceRules.Total(world, content, world.Player, "animo"));
            Assert.Equal(1, HouseholdChoiceRules.Total(world, content, world.Player, "carino"));
        }

        [Fact]
        public void LaCompraJusta_BajaLaSaludDeAPoco_SoloSiViveSolo()
        {
            ContentDatabase content = Content();
            World world = new LifeSession(content, 1).World;
            world.Player.GroceryBasketId = "compra.justa";
            Assert.Equal(0, HouseholdChoiceRules.Total(world, content, world.Player, "salud"));

            world.Player.SetFlag(HousingRules.LivesOnOwnFlag);
            Assert.Equal(-2, HouseholdChoiceRules.Total(world, content, world.Player, "salud"));

            world.Player.GroceryBasketId = "compra.basica";
            Assert.Equal(0, HouseholdChoiceRules.Total(world, content, world.Player, "salud"));
        }

        [Fact]
        public void Paquetes_UnAporteQueNoExiste_OFueraDeRango_EsUnError()
        {
            ContentLoadException unknown = Assert.Throws<ContentLoadException>(() => Content(@"""aporta"": { ""suerte"": 1 }"));
            Assert.Contains(unknown.Errors, e => e.Message.Contains("aporta 'suerte' no existe"));

            ContentLoadException tooMuch = Assert.Throws<ContentLoadException>(() => Content(@"""aporta"": { ""energia"": -9 }"));
            Assert.Contains(tooMuch.Errors, e => e.Message.Contains("va de -3 a 3"));

            ContentLoadException month = Assert.Throws<ContentLoadException>(() => Content(@"""aporta"": { ""energia"": -1 }, ""meses"": [13]"));
            Assert.Contains(month.Errors, e => e.Message.Contains("meses van de 1 a 12"));
        }

        [Fact]
        public void Chile_CadaOpcionDeLosGastos_DiceLoQueDaYLoQueQuita()
        {
            ContentDatabase content = RepoPacks.Content;
            var cuidando = (ServiceOptionDefinition)FindOption(content, "servicio.cuentas.cuidando");
            Assert.Equal(-3, cuidando.Contribution("energia", 7));
            Assert.Equal(0, cuidando.Contribution("energia", 1));
            Assert.Equal(2, FindOption(content, "servicio.transporte.caminando").Contribution("salud", 1));
            Assert.Equal(-1, FindOption(content, "servicio.personales.austero").Contribution("carino", 1));
            Assert.Equal(1, content.GetCountry("pais.chile").Economy!.Groceries!.Basket("compra.con_antojos")!.Contribution("animo", 1));
        }

        private static HouseholdChoiceDefinition FindOption(ContentDatabase content, string optionId)
        {
            foreach (ServiceDefinition service in content.GetCountry("pais.chile").Economy!.Services)
            {
                ServiceOptionDefinition? option = service.Option(optionId);
                if (option != null)
                {
                    return option;
                }
            }

            throw new System.InvalidOperationException(optionId);
        }
    }
}
