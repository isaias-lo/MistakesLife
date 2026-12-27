using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La portada del menú es tu vida (idea 74).</summary>
    public class CoverTests
    {
        [Theory]
        [InlineData("pais.chile", "PAES")]
        [InlineData("pais.argentina", "secundario")]
        public void Portada_EnElUltimoAnoDelColegio_DiceLoQueViene(string country, string next)
        {
            var session = new LifeSession(RepoPacks.Content, 6, country);
            session.LiveChildhood();
            var presenter = new LifePresenter(session);
            CoverView cover = presenter.Cover()!;

            Assert.Contains(next, cover.Headline);
            Assert.StartsWith(session.World.Player.FirstName, cover.Headline);
            Assert.Contains("años, ", cover.Who);
            Assert.True(cover.You.IsPlayer);
        }

        [Fact]
        public void Portada_ConUnaDecisionPendiente_AvisaQueTeTocaDecidir()
        {
            var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, 6, "pais.chile"));
            Assert.Contains("quedó en", presenter.Cover()!.Headline);
            for (int i = 0; i < 400 && presenter.Phase == LifePhase.Living; i++)
            {
                presenter.AdvanceUntilSomething();
            }

            Assert.Equal(LifePhase.Choosing, presenter.Phase);
            Assert.Contains("decidir", presenter.Cover()!.Headline);
        }
    }
}
