using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D7a-6a: dónde vivir en Buenos Aires. Los 4 lugares que eligió Isaias (La Matanza y Florencio
    /// Varela, Caballito y Palermo), sus 9 viviendas (elegidas el 29-11-2026) y lo que piden para
    /// alquilar en Argentina, con la comisión que en la Ciudad no paga el inquilino (Ley 5859).
    /// </summary>
    public class ArgentinaHousingTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Argentina a los 26 años, con sueldo y plata de sobra para entrar a cualquier aviso.</summary>
        private static LifeSession Worker()
        {
            var session = new LifeSession(Content, 5, "pais.argentina");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Routine = new Routine("prueba");
            player.Delinquent = false;
            decimal today = PayrollCalculator.ToToday(100000000m, world.EconomyOf("pais.argentina")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, today, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, today, new List<PayslipLine>(), today);
            player.Money = today * 100;
            return session;
        }

        private static RentalListing ByAgency(LifeSession session, string communeId)
        {
            for (int month = 0; month < 13; month++)
            {
                RentalListing? found = ListingRules.Listings(session.World, Content, session.World.Player, communeId).FirstOrDefault(l => l.ByAgency);
                if (found != null)
                {
                    return found;
                }

                new WeekCycle().AdvanceWeeks(session.World, 4, out _);
            }

            throw new Xunit.Sdk.XunitException($"No salió un aviso de inmobiliaria en {communeId} en un año.");
        }

        [Fact]
        public void Paquetes_BuenosAiresTiene4LugaresEnElMapa_Y9ViviendasConAviso_3PorClase()
        {
            var session = new LifeSession(Content, 5, "pais.argentina");
            IReadOnlyList<CommuneDefinition> map = ListingRules.MapCommunes(Content, session.World.Player);

            Assert.Equal(new[] { "comuna.la_matanza", "comuna.florencio_varela", "comuna.caballito", "comuna.palermo" }, map.Select(c => c.Id));
            Assert.Equal(new[] { "baja", "baja", "media", "alta" }, map.Select(c => c.Class));
            List<HousingTypeDefinition> listed = Content.GetCountry("pais.argentina").Economy!.Housing!.Types.Where(t => t.Listed).ToList();
            Assert.Equal(9, listed.Count);
            foreach (string kind in ContentDatabase.HousingClasses)
            {
                Assert.Equal(3, listed.Count(t => t.Class == kind));
            }

            Assert.Contains(listed, t => t.Id == "vivienda.ph");
            Assert.Contains(listed, t => t.Id == "vivienda.depto_monoblock");
        }

        [Fact]
        public void AlquilarPorInmobiliaria_EnLaCiudad_NoPagasComision()
        {
            LifeSession session = Worker();
            RentalListing listing = ByAgency(session, "comuna.palermo");

            EntryCost cost = ListingRules.CostToEnter(session.World, Content, session.World.Player, listing);

            Assert.Equal(0m, cost.AgencyFee);
            Assert.Equal(cost.Deposit + cost.Advance, cost.Total);
        }

        [Fact]
        public void AlquilarPorInmobiliaria_EnElConurbano_PagasUnMesMasIva()
        {
            LifeSession session = Worker();
            RentalListing listing = ByAgency(session, "comuna.la_matanza");

            EntryCost cost = ListingRules.CostToEnter(session.World, Content, session.World.Player, listing);
            decimal rent = ListingRules.Today(session.World, session.World.Player, listing.BaseRent);

            Assert.Equal(System.Math.Round(rent * 1.21m, System.MidpointRounding.AwayFromZero), cost.AgencyFee);
        }

        [Fact]
        public void LaCasaDeLaFamilia_EnBuenosAires_DependeDelBarrioYDelNivel()
        {
            CountryDefinition argentina = Content.GetCountry("pais.argentina");
            CommuneDefinition Commune(string id) => argentina.Cities.SelectMany(c => c.Communes).Single(c => c.Id == id);

            Assert.Equal("vivienda.depto_monoblock", Commune("comuna.la_matanza").FamilyHomeFor(15));
            Assert.Equal("vivienda.casa_de_barrio", Commune("comuna.florencio_varela").FamilyHomeFor(40));
            Assert.Equal("vivienda.ph", Commune("comuna.caballito").FamilyHomeFor(60));
            Assert.Equal("vivienda.casona", Commune("comuna.palermo").FamilyHomeFor(99));
        }

        [Fact]
        public void LaCalleDeCadaLugar_LlevaLoSuyo_YCadaModeloTieneSuScriptDeBlender()
        {
            CountryDefinition argentina = Content.GetCountry("pais.argentina");
            List<CommuneDefinition> communes = argentina.Cities.SelectMany(c => c.Communes).ToList();
            StreetView Street(string id) => StreetView.For(communes.Single(c => c.Id == id), null)!;

            Assert.Contains("barrio.kiosco", Street("comuna.la_matanza").Front);
            Assert.Contains("barrio.estacion_roca", Street("comuna.florencio_varela").Front);
            Assert.Contains("barrio.subte_a", Street("comuna.caballito").Front);
            Assert.Contains("barrio.subte_d", Street("comuna.palermo").Front);
            Assert.True(Street("comuna.palermo").BikeLane);

            string models = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!, "tools", "blender", "modelos");
            foreach (CommuneDefinition commune in communes)
            {
                StreetView street = Street(commune.Id);
                foreach (string model in street.Houses.Concat(street.Front))
                {
                    Assert.True(System.IO.File.Exists(System.IO.Path.Combine(models, model + ".py")), $"Falta el modelo {model} de la calle de {commune.Id}.");
                }
            }
        }

        [Fact]
        public void CadaViviendaConAviso_TieneSuFotoYSuInteriorEnBlender()
        {
            string models = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!, "tools", "blender", "modelos");
            foreach (HousingTypeDefinition type in Content.GetCountry("pais.argentina").Economy!.Housing!.Types.Where(t => t.Listed))
            {
                string name = type.Id.Substring("vivienda.".Length);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(models, type.Id + ".py")), $"Falta la foto de {type.Id}.");
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(models, "interior." + name + ".py")), $"Falta el interior de {type.Id}.");
            }
        }
    }
}
