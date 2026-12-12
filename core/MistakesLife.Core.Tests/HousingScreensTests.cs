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
    /// D7a-3: lo que muestran las pantallas de Dónde vives (bocetos aprobados por Isaias el
    /// 28-11-2026): el mapa, la ficha de la comuna, los avisos, el aviso abierto con lo que te piden
    /// y sus salidas, los roomies y tu arriendo.
    /// </summary>
    public class HousingScreensTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifePresenter Adult(decimal net, decimal money)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            // Un horario vacío: le quedan tardes libres para ir a ver los avisos.
            player.Routine = new Routine("prueba");
            player.Delinquent = false;
            player.Job = new Job(JobKind.Employee, net, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(world.Date, JobKind.Employee, net, new List<PayslipLine>(), net);
            player.WorkStatus = WorkStatus.Working;
            player.Money = money;
            return new LifePresenter(session);
        }

        [Fact]
        public void ElMapa_Muestra4ComunasConSuClaseYDesdeCuanto_DeLaMasCaraALaMasBarata()
        {
            CityMapView map = Adult(800000m, 3000000m).HousingSearch()!;

            Assert.Equal("Buscar dónde vivir · Santiago", map.Title);
            Assert.Equal("ciudad.santiago", map.CityId);
            Assert.Equal(4, map.Communes.Count);
            Assert.Equal("Las Condes", map.Communes[0].Name);
            Assert.Equal("clase alta", map.Communes[0].ClassLabel);
            Assert.StartsWith("desde $", map.Communes[0].FromLabel);
            Assert.Single(map.Communes, c => c.IsHere);
        }

        [Fact]
        public void LaFicha_DiceElViajeYLasTardesQueTeQuita_YLosAvisosDelMes()
        {
            CommuneProfileView profile = Adult(800000m, 3000000m).CommuneProfile("comuna.maipu")!;

            Assert.Equal("Maipú", profile.Name);
            Assert.Equal("Metro Línea 5 y Línea 1 · 50 min", profile.CommuteLabel);
            Assert.Equal("El viaje te quita 1 tiempo libre al mes", profile.CommuteNote);
            Assert.Contains("avisos este mes", profile.RentsLabel);
            Assert.Contains(" a $", profile.RangeLabel);
        }

        [Fact]
        public void LosAvisos_VanDelMasBaratoAlMasCaro_YLoQueNoTeAlcanzaDicePorQue()
        {
            LifePresenter presenter = Adult(800000m, 3000000m);
            IReadOnlyList<ListingRowView> rows = presenter.Listings("comuna.las_condes");

            Assert.NotEmpty(rows);
            Assert.Contains(rows, r => !r.Affordable && r.WhyNot.StartsWith("piden ganar $"));
            Assert.All(presenter.Listings("comuna.las_condes", "departamento"), r => Assert.Equal("vivienda.departamento", r.FormId));
            Assert.All(presenter.Listings("comuna.puente_alto", "alcanza"), r => Assert.True(r.Affordable));
            Assert.Contains("m²", rows[0].Details);
        }

        [Fact]
        public void ElAvisoAbierto_MarcaLoQueTePiden_YSinSueldoSuficienteOfreceAvalRoomieODueno()
        {
            LifePresenter presenter = Adult(800000m, 10000000m);
            ListingRowView expensive = presenter.Listings("comuna.las_condes").First(r => r.Extra.EndsWith("corredora") && !r.Affordable);
            ListingDetailView listing = presenter.Listing(expensive.Id)!;

            Assert.False(listing.CanRent);
            Assert.Equal(4, listing.Requirements.Count);
            Assert.Contains(listing.Requirements, r => !r.Met && r.Label.StartsWith("Ganar 3 veces el arriendo"));
            Assert.Contains(listing.Outs, o => o.Kind == "aval" && o.Title.StartsWith("Pedirle a tu "));
            Assert.Contains(listing.Outs, o => o.Kind == "dueno");
            Assert.Equal("garantía + mes adelantado + comisión (50 % + IVA)", listing.EntryNote);

            HousingAnswerView answer = presenter.RentListing(expensive.Id);
            Assert.False(answer.Done);
            Assert.StartsWith("Piden ganar $", answer.Message);
        }

        [Fact]
        public void Postular_SiTeLoArriendan_TeMudas_YDondeViviesMuestraTuContrato()
        {
            LifePresenter presenter = Adult(5000000m, 10000000m);
            ListingRowView row = presenter.Listings("comuna.maipu", "alcanza").First(r => r.TypeId == "vivienda.casa_pareada");

            HousingAnswerView answer = presenter.RentListing(row.Id);

            Assert.True(answer.Done);
            Assert.Equal("Te lo arriendan", answer.Title);
            LeaseView lease = presenter.CurrentLease()!;
            Assert.Equal("Casa pareada de 2 pisos · Maipú", lease.Title);
            Assert.StartsWith("Quedan ", lease.ContractLabel);
            Assert.StartsWith("Si te vas antes de que termine, pierdes la garantía", lease.LeaveNote);
        }

        [Fact]
        public void Roomies_MuestraLasPiezasLibres_TuGenteConLoQueDiria_YElAviso()
        {
            LifePresenter presenter = Adult(5000000m, 10000000m);
            World world = presenter.Session.World;
            Character player = world.Player;
            presenter.RentListing(presenter.Listings("comuna.maipu", "alcanza").First(r => r.TypeId == "vivienda.casa_pareada").Id);
            var friend = new Character(world.NextCharacterId(), "Camila", "Soto", Sex.Female, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = player.Residence,
            };
            world.AddCharacter(friend);
            friend.SetRelationship(new Relationship(player.Id, 90, 60, 60, 0, RelationshipBond.Friend));
            player.SetRelationship(new Relationship(friend.Id, 90, 60, 60, 0, RelationshipBond.Friend));
            friend.Job = new Job(JobKind.Employee, 2000000m, 1);
            friend.LastPayslip = new Payslip(world.Date, JobKind.Employee, 2000000m, new List<PayslipLine>(), 2000000m);

            RoommatesView view = presenter.Roommates()!;
            Assert.Equal("Quedan 2 piezas libres", view.RoomLabel);
            RoommateRowView row = Assert.Single(view.Candidates, c => c.PersonId == friend.Id);
            Assert.True(row.WouldSayYes);
            Assert.Contains("gana $2.000.000", row.Line);
            Assert.True(view.CanPostAd);

            Assert.True(presenter.InviteRoommate(friend.Id).Done);
            Assert.Single(presenter.Roommates()!.Current);
            Assert.Contains("(con 1 roomie)", presenter.CurrentLease()!.ShareLabel);

            Assert.True(presenter.PostRoommateAd());
            Assert.False(presenter.Roommates()!.CanPostAd);
            Assert.Equal("Publicaste tu aviso. Esperas que te escriban.", presenter.Roommates()!.AdNote);
        }

        [Fact]
        public void LaFichaDeLaComuna_TraeDelitosColegiosYConsultorios_ConSuAno()
        {
            LifePresenter presenter = Adult(850000m, 3000000m);

            IReadOnlyList<ProfileRowView> facts = presenter.CommuneProfile("comuna.puente_alto")!.Facts;

            Assert.Equal(new[] { "delitos", "colegios", "consultorios" }, facts.Select(f => f.Id));
            Assert.Equal("1.612 por cada 100 mil", facts[0].Value);
            Assert.Contains("2023", facts[0].Detail);
            Assert.Equal("196", facts[1].Value);
            Assert.Equal("28 municipales · 160 subvencionados · 8 pagados · año 2024", facts[1].Detail);
            Assert.Equal("10", facts[2].Value);
            Assert.All(new[] { "comuna.la_pintana", "comuna.maipu", "comuna.las_condes" }, id => Assert.Equal(3, presenter.CommuneProfile(id)!.Facts.Count));
        }

        [Fact]
        public void LasPantallas_TraenLosMontosSolos_YLaClaseParaLaFoto()
        {
            LifePresenter presenter = Adult(5000000m, 10000000m);
            CommuneProfileView profile = presenter.CommuneProfile("comuna.maipu")!;
            Assert.StartsWith("$", profile.FromAmount);
            Assert.Contains(profile.FromAmount, profile.RangeLabel);

            ListingRowView row = presenter.Listings("comuna.maipu", "alcanza").First(r => r.TypeId == "vivienda.casa_pareada");
            Assert.Equal("media", row.Class);
            Assert.Equal("media", presenter.Listing(row.Id)!.Class);
            Assert.Equal("baja", presenter.Listings("comuna.puente_alto").First().Class);

            Assert.True(presenter.RentListing(row.Id).Done);
            LeaseView lease = presenter.CurrentLease()!;
            Assert.Equal("vivienda.casa", lease.FormId);
            Assert.Equal("media", lease.Class);
            Assert.StartsWith("$", lease.ShareAmount);
            Assert.Contains(lease.ShareAmount, lease.ShareLabel);
            Assert.Equal(lease.ShareAmount, presenter.Roommates()!.ShareAmount);
        }

        [Fact]
        public void Menor_NoVeElMapaDeAvisos()
        {
            var presenter = new LifePresenter(new LifeSession(Content, 5, "pais.chile"));
            Assert.Null(presenter.HousingSearch());
            Assert.Null(presenter.Roommates());
            Assert.Null(presenter.CurrentLease());
        }
    }
}
