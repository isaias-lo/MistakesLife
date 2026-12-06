using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La flecha de cómo va cada relación (idea 28) y los estados que se agravan (idea 33),
    /// aprobadas por Isaias el 06-12-2026.
    /// </summary>
    public class TrendAndStageTests
    {
        private static LifePresenter NewGame() => new LifePresenter(new LifeSession(RepoPacks.Content, 7));

        private static Character Mother(World world) => world.GetCharacter(world.Player.MotherId!.Value);

        [Fact]
        public void Flecha_SinMesPasadoAnotado_NoHay()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;

            PersonMoodView mood = presenter.PersonMood(Mother(world).Id)!;

            Assert.Equal(string.Empty, mood.TrendWord);
        }

        [Fact]
        public void Flecha_SiElCarinoSubeDesdeElMesPasado_DiceMejora_YSiBajaEmpeora()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            Character mother = Mother(world);
            if (mother.RelationshipWith(world.PlayerId) == null)
            {
                mother.SetRelationship(RelationshipRules.Feelings(world, mother, world.Player));
            }

            StatusSystem.RememberFeelings(world, world.Player);

            mother.RelationshipWith(world.PlayerId)!.Affection += 10;
            PersonMoodView better = presenter.PersonMood(mother.Id)!;
            Assert.Equal(1, better.Trend);
            Assert.Equal("mejora", better.TrendWord);

            mother.RelationshipWith(world.PlayerId)!.Affection -= 11;
            Assert.Equal("igual", presenter.PersonMood(mother.Id)!.TrendWord);

            mother.RelationshipWith(world.PlayerId)!.Resentment += 20;
            PersonMoodView worse = presenter.PersonMood(mother.Id)!;
            Assert.Equal(-1, worse.Trend);
            Assert.Equal("empeora", worse.TrendWord);
        }

        [Fact]
        public void Flecha_SeGuardaConLaPartida()
        {
            var session = new LifeSession(RepoPacks.Content, 7);
            session.World.Player.FeelingsLastMonth[42] = 17;

            Character after = LifeSession.Load(RepoPacks.Content, session.SaveToText()).World.Player;

            Assert.Equal(17, after.FeelingsLastMonth[42]);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(2, 1)]
        [InlineData(5, 1)]
        [InlineData(6, 2)]
        [InlineData(20, 2)]
        public void Cansancio_SubeDeEtapaConLosMeses(int months, int stage)
        {
            Assert.Equal(stage, StatusRules.TiredStage(months));
        }

        [Fact]
        public void Cansancio_ConPocaEnergia_EsUnEstado_YSeisMesesDespuesEsAgotamientoYPideMedico()
        {
            LifePresenter presenter = NewGame();
            World world = presenter.Session.World;
            Character player = world.Player;
            player.Stats.Energy = 10;

            StatusView fresh = presenter.Statuses().Single(s => s.Id == "cansancio");
            Assert.Equal("Poca energía", fresh.Title);
            Assert.Equal("−inteligencia", fresh.Effect);
            Assert.False(fresh.SeeDoctor);

            player.StatusSince["cansancio"] = world.Date.AddWeeks(-(7 * GameDate.WeeksPerYear / 12)).TotalWeeks;
            StatusView exhausted = presenter.Statuses().Single(s => s.Id == "cansancio");
            Assert.Equal(2, exhausted.Stage);
            Assert.True(exhausted.SeeDoctor);
            Assert.Contains("médico", exhausted.StageNote);
            Assert.Contains(exhausted.Title, new[] { "Agotado", "Agotada" });
        }

        [Fact]
        public void Cansancio_ConEnergiaDeSobra_NoAparece()
        {
            LifePresenter presenter = NewGame();
            presenter.Session.World.Player.Stats.Energy = 70;

            Assert.DoesNotContain(presenter.Statuses(), s => s.Id == "cansancio");
        }
    
        [Fact]
        public void TuMamaSinNadaGuardado_IgualTieneSuFlecha()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            var presenter = new LifePresenter(session);
            int mother = world.Player.MotherId!.Value;

            StatusSystem.RememberFeelings(world, world.Player);

            Assert.True(world.Player.FeelingsLastMonth.ContainsKey(mother));
            Assert.Equal("igual", presenter.PersonMood(mother)!.TrendWord);
        }
    }
}
