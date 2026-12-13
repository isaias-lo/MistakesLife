using System;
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
    /// Vender tu casa (D7b-3c): publicar con tres precios, ofertas de compradores, aceptar o contraofertar,
    /// la venta paso a paso en meses, la venta que se cae (idea 5), bajar el precio (idea 4), la oferta sin
    /// publicar (idea 9) y la liquidación (alzamiento, prepago, corredor, ganancia exenta).
    /// </summary>
    public class HomeSaleTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida de 30 años dueña de una casa (a 3.000 UF o US$ 3.000 x precio) que vive ahí.</summary>
        private static LifeSession Owner(string country = "pais.chile", string commune = "comuna.maipu", string type = "vivienda.casa_pareada", decimal units = 3000, bool livesThere = true)
        {
            var session = new LifeSession(Content, 21, country);
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Money = 50000000m;
            ListingRules.MoveTo(world, Content, player, commune);
            var purchase = new HomePurchase("venta.prueba", commune, type, units, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = livesThere };
            if (livesThere)
            {
                player.SetFlag(HousingRules.LivesOnOwnFlag);
            }

            return session;
        }

        private static void Weeks(World world, int weeks)
        {
            var system = new HomeSaleSystem(Content);
            for (int i = 0; i < weeks; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                system.Tick(world, new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks)));
            }
        }

        /// <summary>Publicada al precio de la tasación y con las ofertas ya llegadas.</summary>
        private static LifeSession WithOffers(string country = "pais.chile", string commune = "comuna.maipu", string type = "vivienda.casa_pareada", bool broker = true)
        {
            LifeSession session = Owner(country, commune, type);
            Assert.Equal(HomeSaleRules.Refusal.None, HomeSaleRules.List(session.World, Content, session.World.Player, 1, broker));
            Weeks(session.World, HomeSaleRules.OfferWeeks(Content, session.World.Player) + 1);
            return session;
        }

        private static int MonthsToFinish(ContentDatabase content, Character player) =>
            HomeSaleRules.Definition(content, player)!.Steps.Sum(s => HomeRentalRules.Weeks(s.Months)) + 2;

        [Fact]
        public void Publicar_TresPrecios_ElDelMedioEsLoQueVale()
        {
            LifeSession session = Owner();
            World world = session.World;
            decimal value = HomeValueRules.Units(world, Content, world.Player)!.Value;
            decimal low = HomeSaleRules.AskedUnits(world, Content, world.Player, 0);
            decimal mid = HomeSaleRules.AskedUnits(world, Content, world.Player, 1);
            decimal high = HomeSaleRules.AskedUnits(world, Content, world.Player, 2);
            Assert.Equal(HomeSaleRules.RoundPrice(value), mid);
            Assert.True(low < mid && mid < high);
        }

        [Fact]
        public void SiEstaArrendada_NoLaPuedeVender()
        {
            LifeSession session = Owner(livesThere: false);
            Character player = session.World.Player;
            player.Home!.Rental = new HomeRental { TenantId = 999 };
            Assert.Equal(HomeSaleRules.Refusal.Rented, HomeSaleRules.WhyNotList(Content, player));
        }

        [Fact]
        public void LasOfertas_LleganDespuesDeLosMeses_YMasBarataLleganMas()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            HomeSaleRules.List(world, Content, player, 2, true);
            int slow = HomeSaleRules.OfferWeeks(Content, player);
            int few = HomeSaleRules.OfferCount(Content, player);
            HomeSaleRules.List(world, Content, player, 0, true);
            Assert.True(HomeSaleRules.OfferWeeks(Content, player) < slow);
            Assert.True(HomeSaleRules.OfferCount(Content, player) > few);

            Weeks(world, HomeSaleRules.OfferWeeks(Content, player) - 2);
            Assert.Empty(HomeSaleRules.Offers(world, player));
            Weeks(world, 3);
            Assert.Equal(HomeSaleRules.OfferCount(Content, player), HomeSaleRules.Offers(world, player).Count);
            Assert.Contains(world.Journal.Where(e => e.CharacterId == player.Id), e => e.TextKey == HomeSaleRules.OffersJournal);
        }

        [Fact]
        public void SinCorredor_TardaMasEnLlegarLasOfertas()
        {
            LifeSession session = Owner();
            World world = session.World;
            HomeSaleRules.List(world, Content, world.Player, 1, true);
            int broker = HomeSaleRules.OfferWeeks(Content, world.Player);
            HomeSaleRules.List(world, Content, world.Player, 1, false);
            Assert.True(HomeSaleRules.OfferWeeks(Content, world.Player) > broker);
        }

        [Fact]
        public void MitadDeLosCompradores_OfreceEntreTresYOchoPorCientoMenos()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            int less = 0;
            const int Tries = 2000;
            for (int i = 0; i < Tries; i++)
            {
                Character buyer = FamilyFactory.CreateTenantApplicant(world, Content, player, 1000 + i);
                double discount = HomeSaleRules.DiscountOf(world, Content, player, buyer);
                if (discount > 0)
                {
                    less++;
                    Assert.InRange(discount, 0.03, 0.08);
                }
            }

            Assert.InRange(less / (double)Tries, 0.45, 0.55);
        }

        [Fact]
        public void Aceptar_EmpiezaLaPromesa_YLuegoSeVende_ConLiquidacion()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            decimal value = HomeValueRules.Money(world, Content, player);
            player.AddDebt(new Debt("deuda.chile.hipotecario", Math.Round(value * 0.5m), 300, 1) { AnnualRate = 0.043 });
            Character buyer = HomeSaleRules.Offers(world, player)[0];
            Assert.Equal(HomeSaleRules.Refusal.None, HomeSaleRules.Accept(world, Content, player, buyer));
            HomeSale sale = player.Home!.Sale!;
            sale.WillFall = false;
            Assert.Equal("promesa", HomeSaleRules.CurrentStep(Content, player)!.Id);
            Assert.Equal(3, HomeSaleRules.StepEnds(Content, player).Count);
            decimal before = player.Money;

            Weeks(world, MonthsToFinish(Content, player));

            Assert.Null(player.Home);
            HomeSaleRecord record = player.SoldHome!;
            Assert.True(record.Mortgage > 0);
            Assert.True(record.Prepayment > 0);
            Assert.True(record.Broker > 0);
            Assert.Equal(0, record.Tax);
            Assert.Equal(record.Price - record.Mortgage - record.Prepayment - record.Broker - record.Costs - record.Tax, record.Net);
            Assert.DoesNotContain(player.Debts, d => d.TypeId == "deuda.chile.hipotecario" && d.Balance > 0);
            Assert.True(player.Money > before);
            Assert.False(player.HasFlag(HousingRules.LivesOnOwnFlag));
            Assert.Contains(world.Journal.Where(e => e.CharacterId == player.Id), e => e.TextKey == HomeSaleRules.SoldJournal);
            Assert.Contains(world.Journal.Where(e => e.CharacterId == player.Id), e => e.TextKey == HomeSaleRules.CreditJournal);
        }

        [Fact]
        public void PrepagoYCorredor_SonLaLeyYLaComision()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            player.AddDebt(new Debt("deuda.chile.hipotecario", 60000000m, 300, 1) { AnnualRate = 0.043 });
            HomeSaleRecord record = HomeSaleRules.Settlement(world, Content, player, 3000, true);
            double monthly = Math.Pow(1.043, 1.0 / 12) - 1;
            Assert.InRange((double)record.Prepayment, 60000000 * monthly * 1.5 * 0.9, 60000000 * monthly * 1.5 * 1.1);
            Assert.Equal(Math.Round(record.Price * 0.02m * 1.19m), record.Broker);
            Assert.Equal(0, HomeSaleRules.Settlement(world, Content, player, 3000, false).Broker);
        }

        [Fact]
        public void GananciaSobreOchoMilUF_PagaDiezPorCiento()
        {
            LifeSession session = Owner(units: 3000);
            World world = session.World;
            Character player = world.Player;
            Assert.Equal(0, HomeSaleRules.Settlement(world, Content, player, 10000, false).Tax);
            HomeSaleRecord record = HomeSaleRules.Settlement(world, Content, player, 13000, false);
            decimal uf = PurchaseRules.UnitValue(world, Content, player);
            Assert.InRange(record.Tax, Math.Round(2000 * uf * 0.1m) - 2, Math.Round(2000 * uf * 0.1m) + 2);
        }

        [Fact]
        public void SiSeCaeElCredito_TeQuedasConLaMulta_YVuelveElAviso()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            Character buyer = HomeSaleRules.Offers(world, player)[0];
            HomeSaleRules.Accept(world, Content, player, buyer);
            player.Home!.Sale!.WillFall = true;
            decimal penalty = HomeSaleRules.Penalty(world, Content, player);
            decimal before = player.Money;

            Weeks(world, MonthsToFinish(Content, player));

            Assert.NotNull(player.Home);
            HomeSale sale = player.Home!.Sale!;
            Assert.False(sale.HasBuyer);
            Assert.Equal(1, sale.Falls);
            Assert.True(penalty > 0);
            Assert.True(player.Money >= before + penalty - 1);
            Assert.Contains(world.Journal.Where(e => e.CharacterId == player.Id), e => e.TextKey == HomeSaleRules.FellJournal);
        }

        [Fact]
        public void SeCaeCercaDelQuincePorCiento()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            HomeSaleDefinition definition = HomeSaleRules.Definition(Content, player)!;
            double average = (definition.PreapprovedChance * definition.FallsThroughPreapproved) + ((1 - definition.PreapprovedChance) * definition.FallsThrough);
            Assert.InRange(average, 0.14, 0.16);
        }

        [Fact]
        public void Arrepentirse_DespuesDeLaPromesa_PagaLaMulta()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            Character buyer = HomeSaleRules.Offers(world, player)[0];
            HomeSaleRules.Accept(world, Content, player, buyer);
            decimal cost = HomeSaleRules.BackOutCost(world, Content, player);
            Assert.True(cost > 0);
            decimal before = player.Money;
            Assert.Equal(HomeSaleRules.Refusal.None, HomeSaleRules.BackOut(world, Content, player));
            Assert.Equal(before - cost, player.Money);
            Assert.NotNull(player.Home);
            Assert.Null(player.Home!.Sale);
        }

        [Fact]
        public void Contraofertar_AlMedio_QuedaEntreLosDos_OSeVa()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            HomeSale sale = player.Home!.Sale!;
            int accepted = 0;
            int declined = 0;
            for (int i = 0; i < 400 && (accepted == 0 || declined == 0); i++)
            {
                Character buyer = FamilyFactory.CreateTenantApplicant(world, Content, player, 2000 + i);
                if (HomeSaleRules.DiscountOf(world, Content, player, buyer) <= 0)
                {
                    continue;
                }

                sale.OfferIds.Add(buyer.Id);
                bool accepts = HomeSaleRules.AcceptsMiddle(world, Content, player, buyer);
                if (accepts && accepted > 0)
                {
                    continue;
                }

                decimal offer = HomeSaleRules.OfferUnits(world, Content, player, buyer);
                HomeSaleRules.Refusal result = HomeSaleRules.Accept(world, Content, player, buyer, HomeRentalRules.Deal.Middle);
                if (accepts)
                {
                    Assert.Equal(HomeSaleRules.Refusal.None, result);
                    Assert.True(sale.AgreedUnits > offer && sale.AgreedUnits < sale.AskedUnits);
                    accepted++;
                    sale.BuyerId = null;
                    sale.Step = -1;
                }
                else
                {
                    Assert.Equal(HomeSaleRules.Refusal.Declined, result);
                    Assert.DoesNotContain(buyer.Id, sale.OfferIds);
                    declined++;
                }
            }

            Assert.True(accepted > 0 && declined > 0);
        }

        [Fact]
        public void BajarElPrecio_QuedaMarcado_YVuelvenLasOfertas()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            HomeSale sale = player.Home!.Sale!;
            decimal asked = sale.AskedUnits;
            Assert.False(HomeSaleRules.SuggestsLowering(world, Content, player));
            Weeks(world, HomeRentalRules.Weeks(2) + 1);
            Assert.True(HomeSaleRules.SuggestsLowering(world, Content, player));

            Assert.Equal(HomeSaleRules.Refusal.None, HomeSaleRules.LowerPrice(world, Content, player));
            Assert.True(sale.Lowered);
            Assert.Equal(asked, sale.FirstAskedUnits);
            Assert.True(sale.AskedUnits < asked);
            Assert.Empty(sale.OfferIds);
            Assert.Equal(HomeSaleRules.Refusal.Lowest, HomeSaleRules.LowerPrice(world, Content, player));
        }

        [Fact]
        public void OfertaSinPublicar_LlegaAlgunasVecesAlAno()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            int offers = 0;
            int months = 0;
            for (int i = 0; i < 300 * GameDate.WeeksPerYear && months < 1200; i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                if (!world.Date.IsFirstWeekOfMonth || player.Home == null)
                {
                    continue;
                }

                months++;
                HomeSaleRules.MaybeUnsolicited(world, Content, player);
                if (player.Home.Sale != null)
                {
                    offers++;
                    Assert.True(player.Home.Sale.Unsolicited);
                    Assert.NotNull(HomeSaleRules.Writer(world, player));
                    HomeSaleRules.Unlist(player);
                }
            }

            double perYear = offers / (months / 12.0);
            Assert.InRange(perYear, 0.005, 0.08);
        }

        [Fact]
        public void Argentina_EnDolares_LaSenaLlegaConElBoleto_YPagasSellos()
        {
            LifeSession session = WithOffers("pais.argentina", "comuna.caballito", "vivienda.dos_ambientes");
            World world = session.World;
            Character player = world.Player;
            Character buyer = HomeSaleRules.Offers(world, player)[0];
            HomeSaleRules.Accept(world, Content, player, buyer);
            HomeSale sale = player.Home!.Sale!;
            sale.WillFall = false;
            Assert.Equal("reserva", HomeSaleRules.CurrentStep(Content, player)!.Id);
            Assert.Equal(0, sale.DepositReceived);
            Weeks(world, HomeRentalRules.Weeks(1) + 1);
            Assert.Equal("boleto", HomeSaleRules.CurrentStep(Content, player)!.Id);
            Assert.True(sale.DepositReceived > 0);
            Assert.Equal(sale.DepositReceived * 2, HomeSaleRules.BackOutCost(world, Content, player));

            Weeks(world, MonthsToFinish(Content, player));
            HomeSaleRecord record = player.SoldHome!;
            Assert.True(record.Costs > 0);
            Assert.Equal(0, record.Tax);
            Assert.Equal(0, record.Prepayment);
        }

        [Fact]
        public void HistorialYVendidasCerca_TienenDatos()
        {
            LifeSession session = Owner();
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, 3 * GameDate.WeeksPerYear, out _);
            Character player = world.Player;
            var history = HomeSaleRules.History(world, Content, player);
            Assert.Equal(4, history.Count);
            Assert.Equal(3000, history[0].Units);
            var nearby = HomeSaleRules.NearbySales(world, Content, player);
            Assert.Equal(3, nearby.Count);
            decimal value = HomeValueRules.Units(world, Content, player)!.Value;
            Assert.All(nearby, s => Assert.InRange(s.Units, value * 0.94m, value * 1.06m));
        }

        [Fact]
        public void VentaYLiquidacion_SeGuardan()
        {
            LifeSession session = WithOffers();
            World world = session.World;
            Character player = world.Player;
            HomeSaleRules.Accept(world, Content, player, HomeSaleRules.Offers(world, player)[0]);
            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            HomeSale sale = loaded.World.Player.Home!.Sale!;
            Assert.Equal(player.Home!.Sale!.AgreedUnits, sale.AgreedUnits);
            Assert.Equal(player.Home.Sale.StepEndsOn, sale.StepEndsOn);
            Assert.Equal(player.Home.Sale.BuyerId, sale.BuyerId);

            player.Home.Sale.WillFall = false;
            Weeks(world, MonthsToFinish(Content, player));
            LifeSession sold = LifeSession.Load(Content, session.SaveToText());
            Assert.Equal(player.SoldHome!.Net, sold.World.Player.SoldHome!.Net);
            Assert.Equal(player.SoldHome.SoldOn, sold.World.Player.SoldHome.SoldOn);
        }

        [Fact]
        public void Pantalla_PublicarOfertasVentaYLiquidacion_EnPesosConUF()
        {
            LifeSession session = Owner();
            World world = session.World;
            Character player = world.Player;
            var presenter = new Presentation.LifePresenter(session);
            Presentation.SellHomeView view = presenter.SellHome()!;
            Assert.Equal("publicar", view.Stage);
            Assert.Equal(3, view.Prices.Count);
            Assert.StartsWith("$", view.Prices[1].Big);
            Assert.Contains("UF", view.Prices[1].Small);
            Assert.Contains("UF", view.UnitNote);
            Assert.True(presenter.ListHomeForSale(1, true).Done);
            Assert.Equal("esperando", presenter.SellHome()!.Stage);
            Assert.NotEmpty(presenter.SellHome()!.Visits);

            HomeSaleRules.ReceiveOffers(world, Content, player);
            view = presenter.SellHome()!;
            Assert.Equal("ofertas", view.Stage);
            Assert.NotEmpty(view.Offers);
            Assert.True(presenter.AcceptHomeOffer(view.Offers[0].PersonId).Done);
            view = presenter.SellHome()!;
            Assert.Equal("venta", view.Stage);
            Assert.Equal(5, view.Steps.Count);
            Assert.NotEmpty(view.MoveNote);

            Presentation.OwnedHomeView owned = presenter.OwnedHome()!;
            Assert.StartsWith("$", owned.ValueLabel);
            Assert.NotEmpty(owned.SellDoor);

            player.Home!.Sale!.WillFall = false;
            HomeSaleRules.Complete(world, Content, player);
            Assert.Null(presenter.SellHome());
            Presentation.SoldHomeView sold = presenter.SoldHome()!;
            Assert.True(sold.Recent);
            Assert.NotEmpty(sold.Lines);
            Assert.Equal("VENDIDA", sold.Stamp);
        }

        [Fact]
        public void Pantalla_Argentina_EnDolaresConPesosAlLado()
        {
            LifeSession session = Owner("pais.argentina", "comuna.caballito", "vivienda.dos_ambientes", units: 100000);
            var presenter = new Presentation.LifePresenter(session);
            Presentation.SellHomeView view = presenter.SellHome()!;
            Assert.Contains("US$", view.Prices[1].Big);
            Assert.StartsWith("$", view.Prices[1].Small);
            Assert.Empty(view.UnitNote);
            Assert.Contains(view.Prices[1].Lines, l => l.Title == "Tu mitad de Sellos");
        }
    }
}
