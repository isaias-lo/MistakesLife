using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Arrendar tu casa (D7b-3b): la publicas en Mi Techo o Mudate, te escriben postulantes con su ficha,
    /// eliges a uno, te paga cada mes con su reajuste y se va cuando le pides la casa con el aviso de la ley.
    /// </summary>
    public class HomeRentalTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida de 30 años dueña de una casa en esa comuna, que vive en otro lado (o ahí).</summary>
        private static LifeSession Owner(string country, string commune, string type, bool livesThere = false, decimal commonFees = 0)
        {
            var session = new LifeSession(Content, 21, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Money = 50000000m;
            ListingRules.MoveTo(world, Content, player, commune);
            var purchase = new HomePurchase("venta.prueba", commune, type, 3000, commonFees, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = livesThere };
            return session;
        }

        /// <summary>Corre semanas con el sistema del arriendo de tu casa.</summary>
        private static void Weeks(World world, int weeks)
        {
            var system = new HomeRentalSystem(Content);
            for (int i = 0; i < weeks; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                system.Tick(world, new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks)));
            }
        }

        private static LifeSession WithApplicants(string country = "pais.chile", string commune = "comuna.maipu", string type = "vivienda.casa_pareada", bool broker = false)
        {
            LifeSession session = Owner(country, commune, type);
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.List(session.World, Content, session.World.Player, 1, 1, broker));
            Weeks(session.World, 3);
            return session;
        }

        [Fact]
        public void SiViveEnSuCasa_NoLaPuedePublicar()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada", livesThere: true);

            Assert.Equal(HomeRentalRules.Refusal.LivesThere, HomeRentalRules.List(session.World, Content, session.World.Player, 1, 1, false));
            Assert.Equal("no_puede", new LifePresenter(session).HomeRental()!.Stage);
        }

        [Fact]
        public void AlPrecioDeLaComuna_PideElArriendoTipico_YMasCaroLleganMenosPostulantes()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada");
            Character player = session.World.Player;
            decimal market = HomeRentalRules.MarketRentBase(Content, player)!.Value;

            Assert.Equal(market, HomeRentalRules.AskedBase(Content, player, 1));
            Assert.True(HomeRentalRules.AskedBase(Content, player, 2) > market);
            HomeRentalRules.List(session.World, Content, player, 2, 1, false);
            Assert.Equal(1, HomeRentalRules.ApplicantCount(Content, player));
        }

        [Fact]
        public void DespuesDeUnasSemanas_EscribenLosPostulantes_YLlegaElCorreo()
        {
            LifeSession session = WithApplicants();
            World world = session.World;

            Assert.Equal(3, HomeRentalRules.Applicants(world, world.Player).Count);
            Assert.Contains(world.Journal, j => j.TextKey == HomeRentalRules.ApplicantsJournal);
            Assert.All(HomeRentalRules.Applicants(world, world.Player), a => Assert.InRange(a.AgeInYears(world.Date), 24, 60));
        }

        [Fact]
        public void SinCorredor_NoSabeSiTienenDeudas_ConCorredorSi()
        {
            LifeSession alone = WithApplicants();
            Assert.All(new LifePresenter(alone).HomeRental()!.Applicants, a => Assert.False(a.DebtsBad));
            Assert.False(HomeRentalRules.KnowsDebts(alone.World.Player));

            LifeSession broker = WithApplicants(broker: true);
            Assert.True(HomeRentalRules.KnowsDebts(broker.World.Player));
        }

        [Fact]
        public void LaReferencia_DeUnMorosoQueNoMiente_EsMala()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character applicant = HomeRentalRules.Applicants(world, world.Player)[0];
            applicant.Delinquent = true;

            HomeRentalRules.Reference reference = HomeRentalRules.ReferenceOf(world, Content, world.Player, applicant);

            Assert.NotEqual(HomeRentalRules.Reference.Late, reference);
            Assert.Equal(reference, HomeRentalRules.ReferenceOf(world, Content, world.Player, applicant));
        }

        [Fact]
        public void ElIngresoDeUnPostulanteQueTrabaja_EsElDeUnHogarDeSuNivel_YSinTrabajoEsCero()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character applicant = HomeRentalRules.Applicants(world, world.Player)[0];
            applicant.Job = null;
            applicant.WorkStatus = WorkStatus.Working;
            applicant.HouseholdLevel = 95;

            (decimal income, bool household) = HomeRentalRules.ApplicantIncome(world, Content, applicant);
            Assert.True(household);
            Assert.Equal(ListingRules.HouseholdIncome(world, Content, applicant), income);

            applicant.WorkStatus = WorkStatus.Unemployed;
            Assert.Equal(0, HomeRentalRules.ApplicantIncome(world, Content, applicant).Income);
        }

        [Fact]
        public void AlElegir_RecibeLaGarantiaYElPrimerMes_YElArrendatarioSeMuda()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            Character tenant = HomeRentalRules.Applicants(world, player)[0];
            decimal before = player.Money;

            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, player, tenant));

            decimal rent = player.Home!.Rental!.MonthlyRent;
            Assert.Equal(before + (rent * 2), player.Money);
            Assert.Equal(tenant.Id, player.Home.Rental.TenantId);
            Assert.Equal("comuna.maipu", tenant.Residence!.CommuneId);
            Assert.Empty(HomeRentalRules.Applicants(world, player));
            Assert.Contains(world.Journal, j => j.TextKey == HomeRentalRules.RentedJournal);
            Assert.False(HomeKeysRules.CanMoveIn(player));
        }

        [Fact]
        public void ConCorredor_PagaMedioMesMasIva()
        {
            LifeSession session = WithApplicants(broker: true);
            World world = session.World;
            Character player = world.Player;
            decimal before = player.Money;

            HomeRentalRules.Accept(world, Content, player, HomeRentalRules.Applicants(world, player)[0]);

            decimal rent = player.Home!.Rental!.MonthlyRent;
            decimal fee = System.Math.Round(rent * 0.5m * 1.19m, 0, System.MidpointRounding.AwayFromZero);
            Assert.Equal(before + (rent * 2) - fee, player.Money);
        }

        [Fact]
        public void EnArgentina_LaComisionEsEl415PorCientoDelContrato()
        {
            LifeSession session = Owner("pais.argentina", "comuna.caballito", "vivienda.dos_ambientes");
            decimal fee = HomeRentalRules.BrokerFee(session.World, Content, session.World.Player, 100000);

            Assert.Equal(System.Math.Round(100000m * 24 * 0.0415m * 1.21m, 0, System.MidpointRounding.AwayFromZero), fee);
        }

        [Fact]
        public void CadaMes_LePagaElArriendo_YLosGastosComunesLosPagaElArrendatario()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.depto_dos_dormitorios", commonFees: 60000);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(60000, ExpenseSystem.CommonFeesShare(world, player, 1));
            HomeRentalRules.List(world, Content, player, 1, 1, false);
            Weeks(world, 3);
            HomeRentalRules.Accept(world, Content, player, HomeRentalRules.Applicants(world, player)[0]);
            decimal before = player.Money;

            Weeks(world, 10);

            Assert.True(player.Money >= before + (player.Home!.Rental!.MonthlyRent * 2));
            Assert.Equal(0, ExpenseSystem.CommonFeesShare(world, player, 1));
        }

        [Fact]
        public void EnChile_SiLePideLaCasa_SeVaConElAvisoDeLaLeyYLeDevuelveLaGarantia()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            HomeRentalRules.Accept(world, Content, player, HomeRentalRules.Applicants(world, player)[0]);
            Weeks(world, HomeRentalRules.Weeks(13));

            Assert.Equal(3, HomeRentalRules.NoticeMonths(world, Content, player));
            Assert.True(HomeRentalRules.AskForHome(world, Content, player));
            GameDate ends = player.Home!.Rental!.EndsOn!.Value;
            Assert.Equal(world.Date.AddWeeks(HomeRentalRules.Weeks(3)), ends);

            Weeks(world, ends.WeeksSince(world.Date) + 1);

            Assert.Null(player.Home.Rental);
            Assert.Contains(world.Journal, j => j.TextKey == HomeRentalRules.EndedJournal);
            Assert.True(HomeKeysRules.CanMoveIn(player));
        }

        [Fact]
        public void EnArgentina_SoloSeVaAlTerminarElContrato()
        {
            LifeSession session = WithApplicants("pais.argentina", "comuna.caballito", "vivienda.dos_ambientes");
            World world = session.World;
            Character player = world.Player;
            HomeRentalRules.Accept(world, Content, player, HomeRentalRules.Applicants(world, player)[0]);
            GameDate started = world.Date;

            HomeRentalRules.AskForHome(world, Content, player);

            Assert.Equal(started.AddWeeks(HomeRentalRules.Weeks(24)), player.Home!.Rental!.EndsOn);
        }

        [Fact]
        public void ElPresentador_MuestraLasCuentasYLosPostulantes()
        {
            LifeSession session = WithApplicants();
            HomeRentalView view = new LifePresenter(session).HomeRental()!;

            Assert.Equal("postulantes", view.Stage);
            Assert.Equal(3, view.Applicants.Count);
            Assert.NotEmpty(view.MarketLabel);
            Assert.NotEmpty(view.TaxLabel);
        }

        [Fact]
        public void ElArriendo_SeGuardaYSeLee()
        {
            LifeSession session = WithApplicants(broker: true);
            World world = session.World;
            Character player = world.Player;
            HomeRentalRules.Accept(world, Content, player, HomeRentalRules.Applicants(world, player)[0]);
            HomeRentalRules.AskForHome(world, Content, player);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            HomeRental rental = loaded.World.Player.Home!.Rental!;

            Assert.Equal(player.Home!.Rental!.TenantId, rental.TenantId);
            Assert.Equal(player.Home.Rental.MonthlyRent, rental.MonthlyRent);
            Assert.Equal(player.Home.Rental.EndsOn, rental.EndsOn);
            Assert.True(rental.ByBroker);
        }

        /// <summary>Un postulante más de su aviso, de los que piden rebaja (o no) y aceptan quedarse al medio (o no).</summary>
        private static Character ExtraApplicant(World world, Character player, bool discount, bool? middle = null)
        {
            for (int i = 10; i < 400; i++)
            {
                Character applicant = Life.FamilyFactory.CreateTenantApplicant(world, Content, player, i);
                bool asks = HomeRentalRules.DiscountOf(world, Content, player, applicant) > 0;
                if (asks == discount && (middle == null || HomeRentalRules.AcceptsMiddle(world, Content, player, applicant) == middle))
                {
                    player.Home!.Rental!.ApplicantIds.Add(applicant.Id);
                    return applicant;
                }
            }

            throw new Xunit.Sdk.XunitException("No salió ningún postulante así en 390 intentos.");
        }

        [Fact]
        public void QuienPideRebaja_SiLeAceptasLaSuya_PagaMenos()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            decimal asked = player.Home!.Rental!.BaseRent;
            Character applicant = ExtraApplicant(world, player, discount: true);

            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, player, applicant, HomeRentalRules.Deal.Theirs));

            Assert.Equal(System.Math.Round(asked * 0.95m / 1000m, System.MidpointRounding.AwayFromZero) * 1000m, player.Home.Rental.BaseRent);
        }

        [Fact]
        public void QuienNoPideRebaja_PagaLoQuePides_AunqueDigasAlMedio()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            decimal asked = player.Home!.Rental!.BaseRent;
            Character applicant = ExtraApplicant(world, player, discount: false);

            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, player, applicant, HomeRentalRules.Deal.Middle));

            Assert.Equal(asked, player.Home.Rental.BaseRent);
        }

        [Fact]
        public void AlMedio_SiAcepta_PagaLaMitadDeLaRebaja_YSiNoSeVa()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            decimal asked = player.Home!.Rental!.BaseRent;
            Character leaves = ExtraApplicant(world, player, discount: true, middle: false);

            Assert.Equal(HomeRentalRules.Refusal.Declined, HomeRentalRules.Accept(world, Content, player, leaves, HomeRentalRules.Deal.Middle));
            Assert.DoesNotContain(leaves.Id, player.Home.Rental.ApplicantIds);
            Assert.Null(player.Home.Rental.TenantId);

            Character stays = ExtraApplicant(world, player, discount: true, middle: true);
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, player, stays, HomeRentalRules.Deal.Middle));
            Assert.Equal(System.Math.Round(asked * 0.975m / 1000m, System.MidpointRounding.AwayFromZero) * 1000m, player.Home.Rental.BaseRent);
        }

        [Fact]
        public void SiUnPostulanteConoceAAlguienDeTuGente_SaleEnSuCarta()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            Character applicant = HomeRentalRules.Applicants(world, player)[0];
            Character friend = Life.FamilyFactory.CreateTenantApplicant(world, Content, player, 50);
            Life.RelationshipRules.SetBond(world, player, friend, RelationshipBond.Friend);
            Life.RelationshipRules.SetBond(world, applicant, friend, RelationshipBond.Friend);

            Assert.Equal(friend.Id, HomeRentalRules.CommonAcquaintance(world, player, applicant)?.Id);
            TenantApplicantView card = new LifePresenter(session).HomeRental()!.Applicants.First(a => a.PersonId == applicant.Id);
            Assert.Contains(friend.FirstName, card.Knows);
            Assert.Equal(friend.Id, card.KnowsId);
        }

        [Fact]
        public void LaPantalla_SeViveEnMiTecho_ConLaFranjaLosPasosYLasCajas()
        {
            LifeSession session = Owner("pais.chile", "comuna.maipu", "vivienda.casa_pareada");
            HomeRentalView view = new LifePresenter(session).HomeRental()!;

            Assert.Equal("publicar", view.Stage);
            Assert.Equal("mitecho", view.Brand);
            Assert.Equal(3, view.Prices.Count);
            Assert.True(view.Prices[0].Position < view.Prices[1].Position && view.Prices[1].Position < view.Prices[2].Position);
            Assert.True(view.BandFrom < view.Prices[1].Position && view.Prices[1].Position < view.BandTo);
            Assert.NotEmpty(view.Prices[0].Count);
            Assert.NotEmpty(view.BandLow);
            Assert.NotEmpty(view.YieldBig);
            Assert.NotEmpty(view.YieldCompare);
            Assert.NotEmpty(view.Sign);

            LifeSession argentina = Owner("pais.argentina", "comuna.caballito", "vivienda.departamento");
            Assert.Equal("mudate", new LifePresenter(argentina).HomeRental()!.Brand);
        }

        [Fact]
        public void Arrendada_MuestraSuCaraElReciboYLaTiraDelAno_YSuArriendoEntraEnTuAnoEnCifras()
        {
            LifeSession session = WithApplicants();
            World world = session.World;
            Character player = world.Player;
            Character tenant = HomeRentalRules.Applicants(world, player)[0];
            HomeRentalRules.Accept(world, Content, player, tenant);
            Weeks(world, 6);

            HomeRentalView view = new LifePresenter(session).HomeRental()!;
            Assert.Equal("arrendada", view.Stage);
            Assert.Equal(tenant.Id, view.TenantId);
            Assert.Equal(12, view.Months.Count);
            Assert.True(view.Months[0].Paid);
            Assert.Contains(view.Months, m => !m.Paid);
            Assert.NotEmpty(view.NextAdjust);
            if (player.Account != null)
            {
                Assert.NotNull(view.Receipt);
                int year = world.Date.Year;
                Weeks(world, (GameDate.WeeksPerYear - world.Date.WeekOfYear) + 1);
                YearInNumbersView? numbers = new LifePresenter(session).YearInNumbers(year);
                Assert.NotNull(numbers);
                Assert.Contains(numbers!.Money, l => l.Label == new LifePresenter(session).Text("ui.ano.tu_casa"));
            }
        }
    }
}
