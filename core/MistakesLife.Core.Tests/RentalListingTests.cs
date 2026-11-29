using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D7a-1: buscar dónde vivir en el mapa de Santiago y arrendar por aviso, con lo que de verdad
    /// piden en Chile (bocetos aprobados por Isaias el 28-11-2026).
    /// </summary>
    public class RentalListingTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, en Puente Alto, con sueldo líquido y plata a mano.</summary>
        private static LifeSession Worker(decimal net = 850000m, decimal money = 3000000m, JobKind kind = JobKind.Employee, int monthsInJob = 12)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            // Un horario vacío: le quedan tardes libres para ir a ver los avisos.
            player.Routine = new Routine("prueba");
            player.Delinquent = false;
            decimal today = PayrollCalculator.ToToday(net, world.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(kind, today, 1) { MonthsInJob = monthsInJob };
            player.LastPayslip = new Payslip(world.Date, kind, today, new List<PayslipLine>(), today);
            player.Money = money;
            return session;
        }

        private static RentalListing First(LifeSession session, string communeId, string typeId, bool byAgency) =>
            ListingRules.Listings(session.World, Content, session.World.Player, communeId)
                .Where(l => l.TypeId == typeId && l.ByAgency == byAgency)
                .OrderBy(l => l.BaseRent)
                .FirstOrDefault()
            ?? Others(session, communeId, typeId, byAgency);

        /// <summary>Si este mes no hay un aviso así, busca en los meses que vienen (los avisos cambian cada mes).</summary>
        private static RentalListing Others(LifeSession session, string communeId, string typeId, bool byAgency)
        {
            for (int week = 0; week < 52; week += 4)
            {
                new WeekCycle().AdvanceWeeks(session.World, 4, out _);
                RentalListing? found = ListingRules.Listings(session.World, Content, session.World.Player, communeId)
                    .FirstOrDefault(l => l.TypeId == typeId && l.ByAgency == byAgency);
                if (found != null)
                {
                    return found;
                }
            }

            throw new Xunit.Sdk.XunitException($"No salió un aviso de {typeId} en {communeId} en un año.");
        }

        private static void Prepare(LifeSession session, decimal net, decimal money)
        {
            Character player = session.World.Player;
            decimal today = PayrollCalculator.ToToday(net, session.World.EconomyOf("pais.chile")!.PriceIndex);
            player.Job = new Job(JobKind.Employee, today, 1) { MonthsInJob = 12 };
            player.LastPayslip = new Payslip(session.World.Date, JobKind.Employee, today, new List<PayslipLine>(), today);
            player.Delinquent = false;
            player.Money = money;
        }

        [Fact]
        public void Paquetes_SantiagoTiene4ComunasEnElMapa_Y9ViviendasConAviso_3PorClase()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            IReadOnlyList<CommuneDefinition> map = ListingRules.MapCommunes(Content, session.World.Player);

            Assert.Equal(new[] { "comuna.puente_alto", "comuna.la_pintana", "comuna.maipu", "comuna.las_condes" }, map.Select(c => c.Id));
            Assert.Equal(new[] { "baja", "baja", "media", "alta" }, map.Select(c => c.Class));
            List<HousingTypeDefinition> listed = Content.GetCountry("pais.chile").Economy!.Housing!.Types.Where(t => t.Listed).ToList();
            Assert.Equal(9, listed.Count);
            foreach (string kind in ContentDatabase.HousingClasses)
            {
                Assert.Equal(3, listed.Count(t => t.Class == kind));
            }

        }

        [Fact]
        public void Nacer_EnSantiago_SeReparteEntreLas4ComunasSegunSuPoblacion()
        {
            // Censo 2024: Puente Alto 568 mil, Maipú 504 mil, Las Condes 296 mil, La Pintana 175 mil.
            Dictionary<string, int> births = Enumerable.Range(1, 400)
                .Select(seed => WorldFactory.CreateNewLife((ulong)seed, Content, "pais.chile").Player.Residence!.CommuneId)
                .GroupBy(id => id)
                .ToDictionary(g => g.Key, g => g.Count());

            Assert.Equal(4, births.Count);
            Assert.True(births["comuna.puente_alto"] > births["comuna.las_condes"]);
            Assert.True(births["comuna.maipu"] > births["comuna.las_condes"]);
            Assert.True(births["comuna.las_condes"] > births["comuna.la_pintana"]);
        }

        [Fact]
        public void Avisos_SalenIgualesTodoElMes_ConPreciosRedondosCercaDelTipico_YCambianElMesQueViene()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            CommuneDefinition maipu = ListingRules.Commune(Content, player, "comuna.maipu")!;

            IReadOnlyList<RentalListing> first = ListingRules.Listings(session.World, Content, player, maipu.Id);
            IReadOnlyList<RentalListing> again = ListingRules.Listings(session.World, Content, player, maipu.Id);

            Assert.Equal(9, first.Count);
            Assert.Equal(first.Select(l => (l.Id, l.BaseRent, l.ByAgency, l.Floor)), again.Select(l => (l.Id, l.BaseRent, l.ByAgency, l.Floor)));
            Assert.All(first, l =>
            {
                decimal typical = maipu.RentOf(l.TypeId)!.Value;
                Assert.Equal(0m, l.BaseRent % 5000);
                Assert.InRange(l.BaseRent, typical * 0.89m, typical * 1.11m);
                Assert.Equal("media", Content.GetCountry("pais.chile").Economy!.Housing!.Type(l.TypeId)!.Class);
            });
            Assert.All(first.Where(l => l.TypeId == "vivienda.depto_dos_dormitorios"), l => Assert.InRange(l.Floor, 1, 15));
            Assert.All(first.Where(l => l.TypeId == "vivienda.depto_dos_dormitorios"), l => Assert.Equal(60000m, l.BaseCommonFees));
            Assert.Equal(first.OrderBy(l => l.BaseRent).Select(l => l.Id), first.Select(l => l.Id));

            new WeekCycle().AdvanceWeeks(session.World, 5, out _);
            IReadOnlyList<RentalListing> nextMonth = ListingRules.Listings(session.World, Content, player, maipu.Id);
            Assert.Empty(nextMonth.Select(l => l.Id).Intersect(first.Select(l => l.Id)));
        }

        [Fact]
        public void Corredora_PideGanarTresVecesElArriendo_YSinEsoTeRechaza()
        {
            LifeSession session = Worker(net: 850000m);
            RentalListing listing = First(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: true);
            Prepare(session, 850000m, 3000000m);
            Character player = session.World.Player;

            Assert.Equal(ListingRules.Refusal.Income, ListingRules.Rent(session.World, Content, player, listing.Id, null));
            Assert.Equal("comuna.puente_alto", player.Residence!.CommuneId);
            Assert.Null(player.Lease);
            Assert.Equal(3000000m, player.Money);

            decimal needed = ListingRules.IncomeNeeded(session.World, Content, player, listing);
            Assert.Equal(ListingRules.Today(session.World, player, listing.BaseRent) * 3, needed);
            player.LastPayslip = new Payslip(session.World.Date, JobKind.Employee, needed, new List<PayslipLine>(), needed);
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Why(session.World, Content, player, listing, null));
        }

        [Fact]
        public void IrAVerUnAviso_GastaUnaTarde_UnaSolaVezPorAviso_AunqueNoTeLoArrienden()
        {
            LifeSession session = Worker(net: 850000m);
            RentalListing listing = First(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: true);
            Prepare(session, 850000m, 3000000m);
            Character player = session.World.Player;
            int before = FreeTimeRules.Left(session.World, Content, player);
            Assert.False(ListingRules.Visited(session.World, player, listing));

            // No gana lo que piden: fue a verla igual, y la tarde se gastó.
            Assert.Equal(ListingRules.Refusal.Income, ListingRules.Rent(session.World, Content, player, listing.Id, null));
            Assert.True(ListingRules.Visited(session.World, player, listing));
            Assert.Equal(before - ListingRules.VisitAfternoons, FreeTimeRules.Left(session.World, Content, player));

            // Postular de nuevo al mismo aviso no gasta otra tarde.
            ListingRules.Rent(session.World, Content, player, listing.Id, null);
            Assert.Equal(before - ListingRules.VisitAfternoons, FreeTimeRules.Left(session.World, Content, player));
        }

        [Fact]
        public void SinTardesLibres_NoPuedesIrAVerla_YNoTeLaArriendan()
        {
            LifeSession session = Worker();
            RentalListing listing = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: false);
            Prepare(session, 850000m, 3000000m);
            Character player = session.World.Player;
            FreeTimeRules.Spend(session.World, player, FreeTimeRules.Left(session.World, Content, player), "prueba");

            Assert.Equal(ListingRules.Refusal.NoTime, ListingRules.Rent(session.World, Content, player, listing.Id, null));
            Assert.Null(player.Lease);
            Assert.Equal(3000000m, player.Money);
        }

        [Fact]
        public void Corredora_PideContratoConTresMesesEnLaPega_ElDuenoNo()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            RentalListing agency = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: true);
            Prepare(session, 2000000m, 3000000m);
            player.Job = new Job(JobKind.Informal, player.Job!.BaseSalary, 1) { MonthsInJob = 12 };

            Assert.Equal(ListingRules.Refusal.Documents, ListingRules.Why(session.World, Content, player, agency, null));

            RentalListing owner = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: false);
            Prepare(session, 2000000m, 3000000m);
            player.Job = new Job(JobKind.Informal, player.Job!.BaseSalary, 1) { MonthsInJob = 1 };
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Why(session.World, Content, player, owner, null));
        }

        [Fact]
        public void Dicom_LaCorredoraTeRechaza_ElDuenoDirectoNoLoRevisa()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            RentalListing agency = First(session, "comuna.puente_alto", "vivienda.casa_villa", byAgency: true);
            RentalListing owner = First(session, "comuna.puente_alto", "vivienda.casa_villa", byAgency: false);
            Prepare(session, 2000000m, 3000000m);
            player.Delinquent = true;

            Assert.Equal(ListingRules.Refusal.Registry, ListingRules.Why(session.World, Content, player, agency, null));
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Why(session.World, Content, player, owner, null));
        }

        [Fact]
        public void ConAval_LoQueGanaElHogarDeTuMamaReemplazaTuSueldo_SiTeQuiereLoSuficiente()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            RentalListing listing = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: true);
            Prepare(session, 0m, 3000000m);
            player.Job = null;
            Character mother = session.World.GetCharacter(player.MotherId!.Value);
            Assert.Contains(mother, ListingRules.GuarantorCandidates(session.World, player));
            mother.HouseholdLevel = 95;
            mother.Delinquent = false;
            Relationship love = mother.RelationshipWith(player.Id) ?? new Relationship(player.Id, 0, 50, 50, 0);
            mother.SetRelationship(love);

            love.Affection = 10;
            Assert.Equal(ListingRules.Refusal.GuarantorRefuses, ListingRules.Why(session.World, Content, player, listing, mother));

            love.Affection = 90;
            // Decil X de la Casen 2024: $4.717.868 al mes, más que 3 veces cualquier depto en block.
            Assert.Equal(PayrollCalculator.ToToday(4717868m, session.World.EconomyOf("pais.chile")!.PriceIndex), ListingRules.HouseholdIncome(session.World, Content, mother));
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Why(session.World, Content, player, listing, mother));
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(session.World, Content, player, listing.Id, mother));
            Assert.Equal(mother.Id, player.Lease!.GuarantorId);
        }

        [Fact]
        public void Arrendar_PagaGarantiaMesAdelantadoYComision_YTeMudasConTuPareja()
        {
            LifeSession session = Worker();
            RentalListing listing = First(session, "comuna.las_condes", "vivienda.depto_conserje", byAgency: true);
            Prepare(session, 5000000m, 5000000m);
            World world = session.World;
            Character player = world.Player;
            var partner = new Character(world.NextCharacterId(), "Ana", "Prueba", Sex.Female, player.BirthDate, new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50))
            {
                Residence = player.Residence,
            };
            world.AddCharacter(partner);
            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            player.CoupleStage = CoupleStage.LivingTogether;
            partner.CoupleStage = CoupleStage.LivingTogether;
            EntryCost cost = ListingRules.CostToEnter(world, Content, player, listing);
            decimal rent = ListingRules.Today(world, player, listing.BaseRent);

            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            Assert.Equal(rent, cost.Deposit);
            Assert.Equal(rent, cost.Advance);
            // Comisión: medio mes más IVA.
            Assert.Equal(System.Math.Round(rent * 0.5m * 1.19m, System.MidpointRounding.AwayFromZero), cost.AgencyFee);
            Assert.Equal(5000000m - cost.Total, player.Money);
            Assert.Equal("vivienda.depto_conserje", player.Lease!.TypeId);
            Assert.Equal("comuna.las_condes", player.Lease.CommuneId);
            Assert.Equal(250000m, player.Lease.BaseCommonFees);
            Assert.Equal(1, player.Lease.PrepaidMonths);
            Assert.Equal("comuna.las_condes", player.Residence!.CommuneId);
            Assert.Equal("comuna.las_condes", partner.Residence!.CommuneId);
            Assert.True(player.HasFlag(HousingRules.LivesOnOwnFlag));
            Assert.Contains(world.Journal, j => j.TextKey == ListingRules.MovedJournal);
            Assert.Equal("vivienda.departamento", Expression.Parse("jugador.vivienda_forma").Evaluate(new EventScope(world, Content, player, null, readOnly: true)).AsText("forma"));
        }

        [Fact]
        public void MesAdelantado_NoSeCobraDeNuevo_YLosGastosComunesSiSeCobranCadaMes()
        {
            LifeSession session = Worker();
            RentalListing listing = First(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: false);
            Prepare(session, 2000000m, 5000000m);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            var cycle = new WeekCycle().Register(new EconomySystem(Content)).Register(new ExpenseSystem(Content));
            int Rents() => player.LastExpenses.Count(l => l.Id == listing.TypeId);
            void ToNextMonth()
            {
                // Avanza hasta la primera semana del mes que viene y la vive (ahí se cobran los gastos).
                do
                {
                    cycle.AdvanceWeeks(world, 1, out _);
                }
                while (!world.Date.IsFirstWeekOfMonth);
                cycle.AdvanceWeeks(world, 1, out _);
            }

            ToNextMonth();
            Assert.Equal(0, Rents());
            Assert.Contains(player.LastExpenses, l => l.Id == ExpenseSystem.CommonFeesLine && l.Amount > 0);
            Assert.Equal(0, player.Lease!.PrepaidMonths);

            ToNextMonth();
            Assert.Equal(1, Rents());
        }

        [Fact]
        public void AlArrendar_LleganDosVecinosConNombre_DeTuComuna_YSeGuardan()
        {
            LifeSession session = Worker();
            Prepare(session, 5000000m, 9000000m);
            World world = session.World;
            Character player = world.Player;
            RentalListing listing = ListingRules.Listings(world, Content, player, "comuna.maipu").First();
            Assert.Empty(NeighborRules.Neighbors(world, player));

            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            IReadOnlyList<Character> neighbors = NeighborRules.Neighbors(world, player);
            Assert.Equal(NeighborRules.Count, neighbors.Count);
            CommuneDefinition commune = ListingRules.Commune(Content, player, "comuna.maipu")!;
            foreach (Character neighbor in neighbors)
            {
                Assert.Equal("comuna.maipu", neighbor.Residence!.CommuneId);
                Assert.InRange(neighbor.AgeInYears(world.Date), NeighborRules.MinAge, NeighborRules.MaxAge);
                Assert.InRange(neighbor.HouseholdLevel, commune.HouseholdLevelMin, commune.HouseholdLevelMax);
                Assert.NotNull(player.RelationshipWith(neighbor.Id));
            }

            // Los momentos "con": "vecino" pasan con ellos, y la pantalla Tu casa los muestra con nombre.
            Assert.Equal(neighbors.Select(n => n.Id), MistakesLife.Core.Devices.ChatSystem.PeopleAs(world, player, "vecino").Select(n => n.Id));
            LeaseView lease = new LifePresenter(session).CurrentLease()!;
            Assert.Equal(NeighborRules.Count, lease.Neighbors.Count);
            Assert.StartsWith(neighbors[0].FirstName, lease.Neighbors[0].Label);

            // Se guardan con la partida.
            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            Assert.Equal(neighbors.Select(n => n.Id), NeighborRules.Neighbors(loaded.World, loaded.World.Player).Select(n => n.Id));
        }

        [Fact]
        public void AlCambiarteDeCasa_LosVecinosDeAntesDejanDeSerlo_PeroLosSiguesConociendo()
        {
            LifeSession session = Worker();
            RentalListing first = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: false);
            Prepare(session, 2000000m, 5000000m);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, first.Id, null));
            List<int> before = NeighborRules.Neighbors(world, player).Select(n => n.Id).ToList();

            RentalListing second = ListingRules.Listings(world, Content, player, "comuna.maipu").First();
            Prepare(session, 5000000m, 9000000m);
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, second.Id, null));

            List<int> after = NeighborRules.Neighbors(world, player).Select(n => n.Id).ToList();
            Assert.Equal(NeighborRules.Count, after.Count);
            Assert.Empty(after.Intersect(before));
            Assert.All(before, id => Assert.NotNull(player.RelationshipWith(id)));

            // Si deja de arrendar, ya no tiene vecinos de arriendo.
            player.Lease = null;
            Assert.Empty(NeighborRules.Neighbors(world, player));
        }

        [Fact]
        public void ElRoboAUnVecino_PasaSegunLasDenunciasRealesDeTuComuna()
        {
            LifeSession session = Worker();
            Prepare(session, 5000000m, 9000000m);
            World world = session.World;
            Character player = world.Player;
            RentalListing listing = ListingRules.Listings(world, Content, player, "comuna.maipu").First();
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            EventDefinition robbery = Content.Events.Single(e => e.Id == "evento.chile.vecino.robo");
            Assert.Equal("vecino", robbery.With);
            double rate = ListingRules.Commune(Content, player, "comuna.maipu")!.Facts!.CrimeReportsPer100k!.Value;
            double factor = robbery.CompiledProbabilityFactor!.Evaluate(new EventScope(world, Content, player, null, readOnly: true)).AsNumber("prueba");

            // Cada vecino tiene, en un año, la probabilidad de su comuna de denunciar un delito grave.
            Assert.Equal(NeighborRules.Count * rate / 100000, factor, 6);
            double weekly = robbery.WeeklyProbabilityTimes(factor);
            Assert.Equal(factor, 1 - System.Math.Pow(1 - weekly, GameDate.WeeksPerYear), 6);
            Assert.InRange(factor, 0.02, 0.06);
        }

        [Fact]
        public void LaCalleDelBarrio_EsLaDeTuComuna_YTuCasaEsLaQueArriendas()
        {
            // Cada comuna de Santiago tiene su calle, y son distintas entre sí.
            List<CommuneDefinition> communes = Content.GetCountry("pais.chile").Cities.SelectMany(c => c.Communes).ToList();
            Assert.All(communes, c => Assert.NotNull(StreetView.For(c, null)));
            Assert.Equal(communes.Count, communes.Select(c => StreetView.For(c, null)!.Signature).Distinct().Count());
            Assert.Contains("barrio.feria", StreetView.For(communes.Single(c => c.Id == "comuna.la_pintana"), null)!.Front);
            Assert.Contains("barrio.metro", StreetView.For(communes.Single(c => c.Id == "comuna.puente_alto"), null)!.Front);
            Assert.True(StreetView.For(communes.Single(c => c.Id == "comuna.maipu"), null)!.BikeLane);
            Assert.Contains("barrio.mall", StreetView.For(communes.Single(c => c.Id == "comuna.las_condes"), null)!.Front);

            LifeSession session = Worker();
            Prepare(session, 5000000m, 9000000m);
            World world = session.World;
            Character player = world.Player;
            var presenter = new LifePresenter(session);
            string before = presenter.Snapshot().Home.Signature;

            RentalListing listing = ListingRules.Listings(world, Content, player, "comuna.maipu").First();
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            // Al mudarte cambia la calle, y tu casa en ella es la vivienda que arrendaste.
            HomeView home = presenter.Snapshot().Home;
            Assert.NotEqual(before, home.Signature);
            Assert.Equal(listing.TypeId, home.Street!.Houses[home.Street.PlayerHouse]);
            Assert.Contains("barrio.supermercado", home.Street.Front);
        }

        [Fact]
        public void LaCasaDeLaFamilia_EsLaViviendaDeSuComunaSegunElNivelDelHogar()
        {
            // En cada comuna de Santiago, la familia más pobre y la más acomodada viven distinto.
            CommuneDefinition puenteAlto = Content.GetCountry("pais.chile").Cities.SelectMany(c => c.Communes).Single(c => c.Id == "comuna.puente_alto");
            Assert.Equal("vivienda.depto_block", puenteAlto.FamilyHomeFor(20));
            Assert.Equal("vivienda.casa_villa", puenteAlto.FamilyHomeFor(45));
            Assert.Equal("vivienda.casa_pareada", puenteAlto.FamilyHomeFor(65));

            // Mientras vive con su familia, la casa por dentro y su casa en la calle son esa vivienda.
            var session = new LifeSession(Content, 5, "pais.chile");
            Character player = session.World.Player;
            CommuneDefinition commune = ListingRules.Commune(Content, player, player.Residence!.CommuneId)!;
            HomeView home = new LifePresenter(session).Snapshot().Home;
            Assert.NotNull(home.DwellingId);
            Assert.Equal(commune.FamilyHomeFor(player.HouseholdLevel), home.DwellingId);
            Assert.Equal(home.DwellingId, home.Street!.Houses[home.Street.PlayerHouse]);
            Assert.Null(home.HousingTypeId);
        }

        [Fact]
        public void TuCasaPorDentro_EsLaViviendaQueArriendas()
        {
            LifeSession session = Worker();
            Prepare(session, 5000000m, 9000000m);
            World world = session.World;
            Character player = world.Player;
            var presenter = new LifePresenter(session);

            // Con la familia, la casa es la vivienda de las familias de su comuna (D7a-5f).
            CommuneDefinition home0 = ListingRules.Commune(Content, player, player.Residence!.CommuneId)!;
            Assert.Equal(home0.FamilyHomeFor(player.HouseholdLevel), presenter.Snapshot().Home.DwellingId);

            RentalListing listing = ListingRules.Listings(world, Content, player, "comuna.maipu").First();
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, listing.Id, null));

            // Al arrendar, la casa por dentro es la de esa vivienda, y su forma sigue siendo la genérica.
            HomeView home = presenter.Snapshot().Home;
            Assert.Equal(listing.TypeId, home.DwellingId);
            Assert.Equal(HousingRules.FormOf(Content, player, listing.TypeId), home.HousingTypeId);
            Assert.Contains(listing.TypeId, home.Signature);
        }

        [Fact]
        public void IrteAntesDeQueTermineElContrato_PierdesLaGarantia()
        {
            LifeSession session = Worker();
            RentalListing first = First(session, "comuna.puente_alto", "vivienda.depto_block", byAgency: false);
            Prepare(session, 2000000m, 5000000m);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, first.Id, null));
            Assert.True(player.Lease!.MonthsLeft > 0);

            RentalListing second = ListingRules.Listings(world, Content, player, "comuna.maipu").First(l => !l.ByAgency || true);
            decimal before = player.Money;
            EntryCost cost = ListingRules.CostToEnter(world, Content, player, second);
            Prepare(session, 5000000m, before);
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(world, Content, player, second.Id, null));

            // Sin devolución de la garantía anterior: solo se paga la entrada nueva.
            Assert.Equal(before - cost.Total, player.Money);
            Assert.Contains(world.Journal, j => j.TextKey == ListingRules.DepositLostJournal);
            Assert.Equal("comuna.maipu", player.Residence!.CommuneId);
        }

        [Fact]
        public void MenorDeEdad_NoPuedeFirmar()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, 16 * GameDate.WeeksPerYear, out _);
            RentalListing listing = ListingRules.Listings(session.World, Content, session.World.Player, "comuna.la_pintana").First();

            Assert.Equal(ListingRules.Refusal.Minor, ListingRules.Rent(session.World, Content, session.World.Player, listing.Id, null));
        }

        [Fact]
        public void ElViajeALaPega_SeLlevaTardesSegunLaComuna_SoloSiTrabajasOEstudias()
        {
            LifeSession session = Worker();
            Character player = session.World.Player;
            Assert.Equal(2, ListingRules.CommuteAfternoons(Content, player));

            player.Residence = new Residence("pais.chile", "ciudad.santiago", "comuna.maipu");
            Assert.Equal(1, ListingRules.CommuteAfternoons(Content, player));
            player.Residence = new Residence("pais.chile", "ciudad.santiago", "comuna.las_condes");
            Assert.Equal(0, ListingRules.CommuteAfternoons(Content, player));

            player.Residence = new Residence("pais.chile", "ciudad.santiago", "comuna.puente_alto");
            player.Job = null;
            player.Studies = null;
            Assert.Equal(0, ListingRules.CommuteAfternoons(Content, player));
        }

        [Fact]
        public void ElPresupuesto_NoGastaMesesDelContrato_AlMirarlo()
        {
            LifeSession session = Worker();
            RentalListing listing = First(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: false);
            Prepare(session, 2000000m, 5000000m);
            Character player = session.World.Player;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(session.World, Content, player, listing.Id, null));
            int months = player.Lease!.MonthsLeft;
            var presenter = new LifePresenter(session);

            BudgetView budget = presenter.Budget()!;
            presenter.Budget();
            presenter.Budget();

            Assert.Equal(months, player.Lease.MonthsLeft);
            Assert.Contains(budget.Groups.SelectMany(g => g.Items), i => i.Id == ExpenseSystem.CommonFeesLine);
        }

        [Fact]
        public void ElContratoPorAviso_SeGuardaConSusGastosComunesYSuAval()
        {
            LifeSession session = Worker();
            RentalListing listing = First(session, "comuna.maipu", "vivienda.depto_dos_dormitorios", byAgency: false);
            Prepare(session, 2000000m, 5000000m);
            Character player = session.World.Player;
            Assert.Equal(ListingRules.Refusal.None, ListingRules.Rent(session.World, Content, player, listing.Id, null));
            player.Lease!.GuarantorId = player.MotherId;

            Lease loaded = LifeSession.Load(Content, session.SaveToText()).World.Player.Lease!;

            Assert.Equal(60000m, loaded.BaseCommonFees);
            Assert.Equal(1, loaded.PrepaidMonths);
            Assert.Equal(player.MotherId, loaded.GuarantorId);
            Assert.Equal("comuna.maipu", LifeSession.Load(Content, session.SaveToText()).World.Player.Residence!.CommuneId);
        }
    }
}
