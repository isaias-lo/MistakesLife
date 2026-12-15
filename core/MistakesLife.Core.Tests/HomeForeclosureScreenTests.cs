using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Lo que se ve si dejas de pagar tu casa (D7b-3d-2): el dividendo atrasado con su timbre, la cuenta
    /// regresiva en meses y el camino al remate (idea 1), ponerte al día desde la pantalla (idea 5), el precio
    /// en la carta de cobranza, la liquidación REMATADA y el aviso de remate sobre la mesa en 3D.
    /// </summary>
    public class HomeForeclosureScreenTests
    {
        private const string MortgageId = "deuda.chile.hipotecario";

        private static readonly System.Lazy<ContentDatabase> Own = new System.Lazy<ContentDatabase>(() => PackLoader.LoadAll(RepoPacks.Directory));

        private static ContentDatabase Content => Own.Value;

        private static LifeSession Owner(decimal balance = 60000000m)
        {
            var session = new LifeSession(Content, 21, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            ListingRules.MoveTo(world, Content, player, "comuna.maipu");
            var purchase = new HomePurchase("remate.pantalla", "comuna.maipu", "vivienda.casa_pareada", 3000, 0, 0, 0, world.Date);
            player.Home = new OwnedHome(purchase, world.Date) { LivesThere = true };
            player.SetFlag(HousingRules.LivesOnOwnFlag);
            double priceIndex = world.EconomyOf("pais.chile")?.PriceIndex ?? 1;
            player.AddDebt(new Debt(MortgageId, balance, 240, priceIndex) { AnnualRate = 0.045 });
            player.Money = 0;
            return session;
        }

        private static void Until(World world, System.Func<bool> done)
        {
            var debts = new DebtSystem(Content);
            var system = new HomeForeclosureSystem(Content);
            for (int i = 0; i < 5 * GameDate.WeeksPerYear && !done(); i++)
            {
                new WeekCycle().AdvanceWeeks(world, 1, out _);
                var context = new WeekContext(world.Date, new GameRandom((ulong)world.Date.TotalWeeks));
                debts.Tick(world, context);
                system.Tick(world, context);
            }

            Assert.True(done());
        }

        private static bool InTrial(LifeSession session) =>
            Scripting.Expression.Parse("jugador.casa_en_juicio").Evaluate(new EventScope(session.World, Content, session.World.Player, null, readOnly: true)).AsBool("prueba");

        [Fact]
        public void AlDia_NoHayPantallaDeAtraso()
        {
            LifeSession session = Owner();
            Assert.Null(new LifePresenter(session).HomeForeclosure());
            Assert.Null(new LifePresenter(session).AuctionedHome());
        }

        [Fact]
        public void DividendoAtrasado_TimbreCuentaRegresivaYCamino()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => HomeKeysRules.Mortgage(Content, world.Player)!.MonthsLate >= 2);

            HomeForeclosureView view = new LifePresenter(session).HomeForeclosure()!;
            Assert.Equal("ATRASADO", view.Stamp);
            Assert.Contains("dividendos atrasados", view.DoorFact);
            Assert.False(string.IsNullOrEmpty(view.Countdown));
            Assert.Equal(5, view.Steps.Count);
            Assert.False(view.CanCatchUp);
            Assert.False(view.Auctioned);
            Assert.False(InTrial(session));
        }

        [Fact]
        public void ConPlata_PonerteAlDia_DesdeLaPantalla()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => HomeKeysRules.Mortgage(Content, world.Player)!.MonthsLate >= 2);
            world.Player.Money = HomeForeclosureRules.ToCatchUp(Content, world.Player) + 1000m;
            var presenter = new LifePresenter(session);
            Assert.True(presenter.HomeForeclosure()!.CanCatchUp);

            HousingAnswerView answer = presenter.CatchUpHome();

            Assert.True(answer.Done);
            Assert.Equal(0, HomeKeysRules.Mortgage(Content, world.Player)!.MonthsLate);
            Assert.Null(presenter.HomeForeclosure());
        }

        [Fact]
        public void LaCartaDeCobranza_PagarMuestraElPrecioYQuedasAlDia()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => world.Player.Home!.Foreclosure?.CollectorId != null);
            world.AddPendingEvent(new PendingEvent("evento.chile.remate.cobranza", world.PlayerId, world.Date, null, new[] { 0, 1, 2 }.ToList(),
                world.Player.Home!.Foreclosure!.CollectorId));

            MomentCardView card = new LifePresenter(session).MomentCard()!;

            Assert.StartsWith("$", card.Choices[0].Price);
            Assert.Contains("Quedas al día con el banco", card.Choices[0].Gains);
            Assert.Equal(string.Empty, card.Choices[1].Price);
        }

        [Fact]
        public void Demandado_TimbreEnJuicio_ReceptorYAvisoEnLaMesa()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => world.Player.Home!.Foreclosure?.Sued == true);

            HomeForeclosureView view = new LifePresenter(session).HomeForeclosure()!;
            Assert.Equal("EN JUICIO", view.Stamp);
            Assert.NotNull(view.PersonId);
            Assert.False(string.IsNullOrEmpty(view.Law));
            Assert.True(InTrial(session));
            Assert.Contains(Content.SceneObjects, o => o.Id == "escena.casa.aviso_remate");
        }

        [Fact]
        public void Rematada_LiquidacionConTimbreYSinAvisoEnLaMesa()
        {
            LifeSession session = Owner();
            World world = session.World;
            Until(world, () => world.Player.ForeclosedHome != null);

            AuctionedHomeView view = new LifePresenter(session).AuctionedHome()!;
            Assert.Contains(view.Stamp, new[] { "REMATADA", T("ui.remate.timbre.para_el_banco") });
            Assert.NotEmpty(view.Lines);
            Assert.True(view.Recent);
            Assert.False(string.IsNullOrEmpty(view.Net));
            Assert.False(InTrial(session));
        }

        private static string T(string key) => Content.Text(key, "es-CL");
    }
}
