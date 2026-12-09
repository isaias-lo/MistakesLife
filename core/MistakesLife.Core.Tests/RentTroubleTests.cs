using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Cuando el arriendo sale mal (D7b-3b-2): tu arrendatario deja de pagar y decides esperar, cobrarle por
    /// escrito, ofrecerle cuotas o demandarlo hasta el lanzamiento.
    /// </summary>
    public class RentTroubleTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida dueña de una casa arrendada a alguien que deja de pagar en el segundo mes.</summary>
        private static LifeSession Rented(string country = "pais.chile", string commune = "comuna.maipu", int? stops = 2, string type = "vivienda.casa_pareada")
        {
            var session = new LifeSession(Content, 21, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Money = 50000000m;
            ListingRules.MoveTo(world, Content, player, commune);
            var purchase = new HomePurchase("venta.prueba", commune, type, 3000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = false };
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.List(world, Content, player, 1, 1, false));
            Weeks(world, 3);
            Character tenant = HomeRentalRules.Applicants(world, player)[0];
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, player, tenant));
            player.Home.Rental!.StopsPayingMonth = stops;
            return session;
        }

        private static void Weeks(World world, int weeks)
        {
            var system = new HomeRentalSystem(Content);
            for (int i = 0; i < weeks; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                system.Tick(world, new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks)));
            }
        }

        /// <summary>Corre semanas hasta que se cumplan esos meses de cobro.</summary>
        private static void Months(World world, int months)
        {
            HomeRental rental = world.Player.Home!.Rental!;
            int target = rental.MonthsIn + months;
            for (int i = 0; i < 80 && world.Player.Home?.Rental != null && rental.MonthsIn < target; i++)
            {
                Weeks(world, 1);
            }
        }

        [Fact]
        public void SiDejaDePagar_SeAtrasa_TeDebeElMes_YTeEscribe()
        {
            LifeSession session = Rented();
            World world = session.World;
            HomeRental rental = world.Player.Home!.Rental!;

            Months(world, 1);

            Assert.Equal(RentTroubleStage.Late, rental.Trouble);
            Assert.Equal(1, rental.MonthsOwed);
            Assert.Equal(rental.MonthlyRent, rental.Owed);
            Assert.Contains(world.Journal, j => j.TextKey == RentTroubleRules.LateJournal);
        }

        [Fact]
        public void QuienPagaSiempre_NoSeAtrasa()
        {
            LifeSession session = Rented(stops: null);
            World world = session.World;

            Months(world, 3);

            Assert.Equal(RentTroubleStage.None, world.Player.Home!.Rental!.Trouble);
            Assert.Equal(0, world.Player.Home.Rental.MonthsOwed);
        }

        [Fact]
        public void CobrarPorEscrito_DejaElPapelFirmableEnTuCarpeta()
        {
            LifeSession session = Rented();
            World world = session.World;
            Months(world, 1);

            Assert.Equal(RentTroubleRules.Refusal.None, RentTroubleRules.Demand(world, Content, world.Player));

            Paper paper = world.Player.Papers.Last();
            Assert.Equal(PaperRules.RentDemand, paper.Kind);
            Assert.Equal("casa", PaperRules.GroupOf(paper.Kind));
            Assert.Contains(PaperRules.RentDemand, SignatureRules.SignedKinds);
            Assert.Contains(world.Player.Home!.Rental?.Trouble ?? RentTroubleStage.None, new[] { RentTroubleStage.None, RentTroubleStage.Demanded });
        }

        [Fact]
        public void LasCuotas_SeOfrecenUnaVez_YSiAceptaPagaArriendoMasCuota()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            Months(world, 2);
            HomeRental rental = player.Home!.Rental!;

            RentTroubleRules.Refusal answer = RentTroubleRules.OfferInstallments(world, Content, player);

            Assert.Equal(RentTroubleRules.Refusal.AlreadyOffered, RentTroubleRules.OfferInstallments(world, Content, player));
            if (answer == RentTroubleRules.Refusal.Declined)
            {
                Assert.Equal(RentTroubleStage.Late, rental.Trouble);
                return;
            }

            Assert.Equal(RentTroubleStage.Installments, rental.Trouble);
            Assert.Null(rental.StopsPayingMonth);
            Months(world, 3);
            Assert.Equal(RentTroubleStage.None, rental.Trouble);
            Assert.Equal(0, rental.Owed);
        }

        [Fact]
        public void LaMitadDeLosArrendatarios_AceptaLasCuotas()
        {
            int accepted = 0;
            const int lives = 40;
            for (int i = 0; i < lives; i++)
            {
                LifeSession session = Rented();
                World world = session.World;
                world.Player.Home!.Rental!.MonthsOwed = 1;
                world.Player.Home.Rental.Owed = 100000;
                world.Player.Home.Rental.Trouble = RentTroubleStage.Late;
                world.Player.Home.Rental.StartedOn = new GameDate(world.Date.TotalWeeks - i);
                accepted += RentTroubleRules.OfferInstallments(world, Content, world.Player) == RentTroubleRules.Refusal.None ? 1 : 0;
            }

            Assert.InRange(accepted, 10, 30);
        }

        [Fact]
        public void LaDemanda_CobraAlAbogado_NoPagaMientrasDura_YElLanzamientoTeDevuelveLaCasa()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            Months(world, 1);
            decimal before = player.Money;

            Assert.Equal(RentTroubleRules.Refusal.None, RentTroubleRules.Sue(world, Content, player));

            HomeRental rental = player.Home!.Rental!;
            Assert.Equal(RentTroubleStage.Lawsuit, rental.Trouble);
            Assert.True(player.Money < before);
            Assert.Equal(PaperRules.RentLawsuit, player.Papers.Last().Kind);
            Assert.Contains(world.Journal, j => j.TextKey == RentTroubleRules.LawsuitJournal);
            int weeks = rental.EvictionOn!.Value.TotalWeeks - world.Date.TotalWeeks;
            Assert.InRange(weeks, HomeRentalRules.Weeks(2), HomeRentalRules.Weeks(4));

            Weeks(world, weeks + 1);

            Assert.Null(player.Home.Rental);
            Assert.Contains(world.Journal, j => j.TextKey == RentTroubleRules.EvictionJournal);
            Assert.DoesNotContain(player.Account?.Movements ?? new System.Collections.Generic.List<BankMovement>(), m => m.Id == HomeRentalRules.DepositBackMovement);
        }

        [Fact]
        public void EnChile_LaRestitucionAnticipada_AcortaElJuicio_EnArgentinaNoExiste()
        {
            LifeSession chile = Rented();
            Months(chile.World, 1);
            RentTroubleRules.Sue(chile.World, Content, chile.World.Player);
            GameDate before = chile.World.Player.Home!.Rental!.EvictionOn!.Value;

            Assert.True(RentTroubleRules.AskEarlyRestitution(chile.World, Content, chile.World.Player));
            Assert.True(chile.World.Player.Home.Rental.EvictionOn!.Value < before);
            Assert.False(RentTroubleRules.CanAskEarlyRestitution(Content, chile.World.Player));

            LifeSession argentina = Rented("pais.argentina", "comuna.caballito", type: "vivienda.dos_ambientes");
            Months(argentina.World, 1);
            RentTroubleRules.Sue(argentina.World, Content, argentina.World.Player);
            Assert.False(RentTroubleRules.CanAskEarlyRestitution(Content, argentina.World.Player));
            int weeks = argentina.World.Player.Home!.Rental!.EvictionOn!.Value.TotalWeeks - argentina.World.Date.TotalWeeks;
            Assert.InRange(weeks, HomeRentalRules.Weeks(6), HomeRentalRules.Weeks(14));
        }

        [Fact]
        public void QuienNoPagabaAntes_DejaDePagarMasVecesQueQuienPagabaAlDia()
        {
            LifeSession session = Rented();
            World world = session.World;
            int good = 0;
            int bad = 0;
            foreach (Character person in world.Characters.Where(c => c.IsAlive && c.AgeInYears(world.Date) >= 18).Take(400))
            {
                bool delinquent = person.Delinquent;
                person.Delinquent = false;
                int conscientiousness = person.Personality.Conscientiousness;
                if (conscientiousness >= 60 && RentTroubleRules.StopsPayingMonth(world, Content, world.Player, person) != null)
                {
                    good++;
                }

                person.Delinquent = true;
                if (RentTroubleRules.StopsPayingMonth(world, Content, world.Player, person) != null)
                {
                    bad++;
                }

                person.Delinquent = delinquent;
            }

            Assert.True(bad > good);
        }
    }
}
