using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-6f, idea 30 aprobada por Isaias el 06-12-2026 (de los porcentajes de logros de Steam):
    /// cada sello del expediente cerrado dice cuántas vidas lo logran, medido con el simulador.
    /// </summary>
    public class SealOddsTests
    {
        private static LifePresenter Adult()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (40 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            return new LifePresenter(session);
        }

        private static SealOddsDefinition Odds(double share) =>
            new SealOddsDefinition { Lives = 400, Shares = new Dictionary<string, double> { ["casa"] = share } };

        [Theory]
        [InlineData(0.81, "Lo logran 8 de cada 10 vidas")]
        [InlineData(0.1, "Lo logran 1 de cada 10 vidas")]
        [InlineData(0.083, "Lo logra 1 de cada 12 vidas")]
        [InlineData(0.97, "Lo logran casi todas las vidas")]
        [InlineData(0, "Casi ninguna vida lo logra")]
        public void ElSelloDiceCuantasVidasLoLogran(double share, string expected)
        {
            Assert.Equal(expected, Adult().OddsLabel(Odds(share), "casa"));
        }

        [Fact]
        public void SinMedicion_NoDiceNada()
        {
            LifePresenter presenter = Adult();

            Assert.Equal(string.Empty, presenter.OddsLabel(null, "casa"));
            Assert.Equal(string.Empty, presenter.OddsLabel(Odds(0.5), "hijos"));
        }

        [Fact]
        public void Chile_TieneLaMedicionDeTodosLosSellos()
        {
            SealOddsDefinition? odds = RepoPacks.Content.GetCountry("pais.chile").SealOdds;

            Assert.NotNull(odds);
            Assert.True(odds!.Lives >= 200);
            Assert.All(SealRules.SealIds, id => Assert.True(odds.Shares.ContainsKey(id), id));
        }

        [Fact]
        public void ElExpedienteCerrado_TraeUnaLineaPorSello_YDeDondeSaleLaCuenta()
        {
            ClosedFileView file = Adult().ClosedFile();

            Assert.Equal(file.Seals.Count, file.Odds.Count);
            Assert.All(file.Odds, o => Assert.StartsWith("Lo log", o.Replace("Casi ninguna vida lo logra", "Lo log")));
            Assert.Contains("vidas en el juego", file.OddsSource);
        }

        [Fact]
        public void ElSimuladorYElExpediente_MidenLoMismo()
        {
            LifePresenter presenter = Adult();
            Dictionary<string, bool> achieved = SealRules.Achieved(presenter.Session.World);

            Assert.All(presenter.ClosedFile().Seals, s => Assert.Equal(achieved[s.Id], s.Done));
        }

        [Fact]
        public void QuienMuereDebiendo_NoTieneElSelloSinDeudas_AunqueLasDeudasPasenALaHerencia()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.AddDebt(new Economy.Debt("deuda.chile.consumo", 300000m, 10, 1));

            Economy.InheritanceSettlement.Settle(world, presenter.Session.Content, world.Player);

            Assert.Empty(world.Player.Debts);
            Assert.False(SealRules.Achieved(world)["sin_deudas"]);
        }

        [Fact]
        public void UnSelloQueNoExiste_OUnaParteFueraDe0a1_EsUnError()
        {
            var content = new ContentDatabase();
            content.AddCountryJson("pack.prueba", "country.json", CountryTests.CountryJson.TrimEnd().TrimEnd('}')
                + ", \"sellos\": { \"vidas\": 10, \"logran\": { \"yate\": 0.1, \"casa\": 1.5 } } }");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("no existe el sello 'yate'"));
            Assert.Contains(ex.Errors, e => e.Message.Contains("'casa' dice 1.5"));
        }
        [Fact]
        public void QuienSeSeparoYNoVolvioAEmparejarse_IgualTuvoPareja()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            if (world.Player.PartnerId.HasValue)
            {
                FamilyFactory.EndPartnership(world, world.Player);
            }

            Assert.False(SealRules.Achieved(world)["pareja"]);

            FamilyFactory.CreatePartner(world, session.Content, world.Player);
            FamilyFactory.EndPartnership(world, world.Player, breakUp: true);

            Assert.Null(world.Player.PartnerId);
            Assert.True(SealRules.Achieved(world)["pareja"]);
        }
    }
}
