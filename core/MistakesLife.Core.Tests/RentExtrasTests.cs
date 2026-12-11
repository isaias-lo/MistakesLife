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
    /// Cuando el arriendo sale mal, parte 2 (D7b-3b-2): el aviso copiado (idea 10), el reajuste con
    /// contraoferta (idea 13), tu referencia del arrendatario (idea 8) y la foto del letrero en tu año (idea 9).
    /// </summary>
    public class RentExtrasTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida de 30 años dueña de una casa en Maipú que no vive ahí, recién publicada.</summary>
        private static LifeSession Listed()
        {
            var session = new LifeSession(Content, 21, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Money = 50000000m;
            ListingRules.MoveTo(world, Content, player, "comuna.maipu");
            var purchase = new HomePurchase("venta.prueba", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = false };
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.List(world, Content, player, 1, 1, false));
            return session;
        }

        /// <summary>Lo mismo, ya arrendada al primer postulante (que paga siempre).</summary>
        private static LifeSession Rented()
        {
            LifeSession session = Listed();
            World world = session.World;
            world.Player.Home!.Rental!.CopiedRent = 0;
            Weeks(world, 3);
            Character tenant = HomeRentalRules.Applicants(world, world.Player)[0];
            Assert.Equal(HomeRentalRules.Refusal.None, HomeRentalRules.Accept(world, Content, world.Player, tenant));
            world.Player.Home.Rental!.StopsPayingMonth = null;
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

        [Fact]
        public void AvisoCopiado_SaleCercaDelTresPorCiento_YMasBarato()
        {
            LifeSession session = Listed();
            World world = session.World;
            HomeRental rental = world.Player.Home!.Rental!;
            int copied = 0;
            const int Tries = 4000;
            for (int week = 0; week < Tries; week++)
            {
                rental.ListedWeek = week;
                CopiedListingRules.Roll(world, Content, world.Player);
                if (rental.CopiedRent > 0)
                {
                    copied++;
                    Assert.True(rental.CopiedRent < rental.BaseRent);
                }
            }

            double share = copied / (double)Tries;
            Assert.InRange(share, 0.015, 0.05);
        }

        [Fact]
        public void SiBajasElAvisoFalsoAntesDeLosPostulantes_NadieCae()
        {
            LifeSession session = Listed();
            World world = session.World;
            Character player = world.Player;
            player.Home!.Rental!.CopiedRent = 500000m;

            Assert.True(CopiedListingRules.TakeDown(world, player));
            Assert.False(CopiedListingRules.TakeDown(world, player));
            Weeks(world, 3);

            Assert.Null(player.Home.Rental.CopyVictimId);
            Assert.Contains(world.Journal, j => j.TextKey == CopiedListingRules.TakenDownJournal);
            Assert.DoesNotContain(world.Journal, j => j.TextKey == CopiedListingRules.CopiedJournal);
        }

        [Fact]
        public void SiElAvisoFalsoSigueArriba_AlguienCae_TeEscribe_YPuedesDenunciarUnaVez()
        {
            LifeSession session = Listed();
            World world = session.World;
            Character player = world.Player;
            player.Home!.Rental!.CopiedRent = 500000m;

            Weeks(world, 3);

            Character? victim = CopiedListingRules.Victim(world, player);
            Assert.NotNull(victim);
            Assert.DoesNotContain(victim!.Id, player.Home.Rental.ApplicantIds);
            Assert.Contains(world.Journal, j => j.TextKey == CopiedListingRules.CopiedJournal);
            Assert.True(CopiedListingRules.Report(world, player));
            Assert.False(CopiedListingRules.Report(world, player));
            Assert.Single(player.PoliceReports, r => r.Kind == CopiedListingRules.ReportKind && r.Filed);
        }

        [Fact]
        public void Reajuste_ConContraoferta_CederDejaLaMitad_YSinRespuestaQuedaCompleto()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            HomeRental rental = player.Home!.Rental!;
            rental.AdjustedPriceIndex = 1.1;
            rental.AdjustFromIndex = 1.0;
            rental.AdjustAskIndex = 1.05;

            Assert.True(RentAdjustmentRules.Answer(world, player, meetHalfway: true));
            Assert.Equal(1.05, rental.AdjustedPriceIndex, 6);
            Assert.False(RentAdjustmentRules.IsAsking(player));

            rental.AdjustedPriceIndex = 1.1;
            rental.AdjustAskIndex = 1.05;
            RentAdjustmentRules.Expire(player);
            Assert.False(RentAdjustmentRules.Answer(world, player, meetHalfway: true));
            Assert.Equal(1.1, rental.AdjustedPriceIndex, 6);
        }

        [Fact]
        public void Reajuste_SeAnota_YLaContraofertaEsLaMitad()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            HomeRental rental = player.Home!.Rental!;
            rental.AdjustedPriceIndex = 1.2;

            RentAdjustmentRules.Adjusted(world, Content, player, 1.0);

            Assert.Equal(1.0, rental.AdjustFromIndex, 6);
            Assert.Contains(world.Journal, j => RentAdjustmentRules.Journals.Contains(j.TextKey));
            if (RentAdjustmentRules.IsAsking(player))
            {
                Assert.Equal(1.1, rental.AdjustAskIndex, 6);
            }
        }

        [Fact]
        public void AlIrseTuArrendatario_DejasTuReferencia_YEsLaQueVeElProximoDueno()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            Character tenant = HomeRentalRules.Tenant(world, player)!;

            HomeRentalRules.End(world, player);

            Assert.Equal(tenant.Id, TenantReviewRules.Pending(world, player)?.Id);
            Assert.True(TenantReviewRules.Review(world, player, HomeRentalRules.Reference.Bad));
            Assert.Null(TenantReviewRules.Pending(world, player));
            Assert.Equal(HomeRentalRules.Reference.Bad, HomeRentalRules.ReferenceOf(world, Content, player, tenant));
            Assert.Contains(world.Journal, j => j.TextKey == TenantReviewRules.ReviewJournal);
        }

        [Fact]
        public void ElLanzamiento_TambienDejaTuReferenciaPendiente()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            int tenant = player.Home!.Rental!.TenantId!.Value;

            RentTroubleRules.Evict(world, player);

            Assert.Equal(tenant, player.Home.LastTenantId);
        }

        [Fact]
        public void LaPantalla_MuestraElAvisoFalso_ElReajusteYLaReferencia()
        {
            LifeSession session = Listed();
            World world = session.World;
            Character player = world.Player;
            player.Home!.Rental!.CopiedRent = 500000m;
            var presenter = new LifePresenter(session);

            CopiedListingView copy = presenter.HomeRental()!.Copy!;
            Assert.True(copy.CanTakeDown);
            Assert.False(copy.CanReport);
            Assert.True(copy.FakeShare < 1);
            Assert.True(presenter.TakeDownCopiedListing().Done);
            Assert.Null(presenter.HomeRental()!.Copy);

            player.Home.Rental.CopiedRent = 0;
            Weeks(world, 3);
            Character tenant = HomeRentalRules.Applicants(world, player)[0];
            HomeRentalRules.Accept(world, Content, player, tenant);
            HomeRental rental = player.Home.Rental;
            rental.AdjustFromIndex = rental.AdjustedPriceIndex;
            rental.AdjustedPriceIndex *= 1.1;
            rental.AdjustAskIndex = rental.AdjustFromIndex * 1.05;
            RentAdjustView adjust = presenter.HomeRental()!.Adjust!;
            Assert.NotEqual(adjust.From, adjust.To);
            Assert.True(presenter.AnswerRentAdjustment(true).Done);

            HomeRentalRules.End(world, player);
            TenantReviewView review = presenter.HomeRental()!.Review!;
            Assert.Equal(3, review.Options.Count);
            Assert.True(presenter.ReviewTenant(0).Done);
            Assert.Equal("Good", tenant.LandlordReview);
        }

        [Fact]
        public void ElAnoQuePublicasteTuCasa_LaFotoEsTuCasaConElLetrero()
        {
            LifeSession session = Listed();
            World world = session.World;
            Weeks(world, 3);
            var presenter = new LifePresenter(session);

            YearPhotoView? photo = presenter.YearPhoto(world.Date.Year);

            Assert.NotNull(photo?.House);
            Assert.Equal("letrero.mitecho", photo!.House!.Sign);
            Assert.Equal("vivienda.casa_pareada", photo.House.TypeId);
        }

        [Fact]
        public void LoNuevo_SeGuardaYSeCarga()
        {
            LifeSession session = Rented();
            World world = session.World;
            Character player = world.Player;
            HomeRental rental = player.Home!.Rental!;
            rental.CopiedRent = 400000m;
            rental.CopyVictimId = player.Id;
            rental.CopyReported = true;
            rental.CopyFiled = true;
            rental.AdjustAskIndex = 1.05;
            rental.AdjustFromIndex = 1.0;
            player.Home.LastTenantId = rental.TenantId;
            player.LandlordReview = "Late";

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            HomeRental back = loaded.World.Player.Home!.Rental!;

            Assert.Equal(400000m, back.CopiedRent);
            Assert.Equal(player.Id, back.CopyVictimId);
            Assert.True(back.CopyReported && back.CopyFiled);
            Assert.Equal(1.05, back.AdjustAskIndex, 6);
            Assert.Equal(1.0, back.AdjustFromIndex, 6);
            Assert.Equal(rental.TenantId, loaded.World.Player.Home.LastTenantId);
            Assert.Equal("Late", loaded.World.Player.LandlordReview);
        }
    }
}
