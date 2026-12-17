using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>"Qué te detiene el tiempo" y "Momentos difíciles" (Configuración > Tu vida, boceto CF4).</summary>
    public class StopTopicsTests
    {
        private static EventDefinition[] Moments => RepoPacks.Content.Events.Where(e => e.Options.Count > 0).ToArray();

        [Fact]
        public void Temas_CasiTodosLosMomentosTienenSuParteDeLaVida_YSoloLasSiete()
        {
            EventDefinition[] moments = Moments;
            string?[] topics = moments.Select(MomentTopics.Of).ToArray();

            Assert.All(topics.Where(t => t != null), t => Assert.Contains(t, MomentTopics.All));
            double covered = topics.Count(t => t != null) / (double)moments.Length;
            Assert.True(covered >= 0.6, $"Solo {covered:P0} de los momentos tienen parte de la vida");
            Assert.All(MomentTopics.All, t => Assert.Contains(t, topics));
        }

        [Fact]
        public void Paquetes_SoloUsanTemasYDificilesQueExisten()
        {
            Assert.All(RepoPacks.Content.Events.Where(e => e.Topic != null), e => Assert.Contains(e.Topic, MomentTopics.All));
            Assert.All(RepoPacks.Content.Events.Where(e => e.Difficult != null), e => Assert.Contains(e.Difficult, EventDefinition.DifficultKinds));
            Assert.Contains(RepoPacks.Content.Events, e => e.Difficult == "muerte");
        }

        [Fact]
        public void ParteApagada_LaDecideLaCostumbre_EnVidaIntensa_PeroNuncaUnMomentoClave()
        {
            var session = new LifeSession(RepoPacks.Content, 3);
            EventDefinition routine = Moments.First(e => MomentTopics.Of(e) == MomentTopics.Studies && !HabitRules.StopsAlways(e, false));
            EventDefinition key = Moments.First(e => MomentTopics.Of(e) == MomentTopics.Studies && e.KeyDay);

            Assert.Equal(LifePace.Intense, session.Pace);
            Assert.False(HabitRules.DecidedByHabit(session.World, routine, session.World.Player, null));

            session.SetQuietTopic(MomentTopics.Studies, true);

            Assert.True(HabitRules.DecidedByHabit(session.World, routine, session.World.Player, null));
            Assert.False(HabitRules.DecidedByHabit(session.World, key, session.World.Player, null));

            session.SetQuietTopic(MomentTopics.Studies, false);
            Assert.False(HabitRules.DecidedByHabit(session.World, routine, session.World.Player, null));
        }

        [Fact]
        public void ParteApagada_SeGuardaYSeLee()
        {
            var session = new LifeSession(RepoPacks.Content, 3);
            session.SetQuietTopic(MomentTopics.Money, true);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Assert.Equal(new[] { MomentTopics.Money }, loaded.World.QuietTopics.ToArray());
        }

        [Fact]
        public void Configuracion_MuestraLasSieteConNombre_YLaLineaDeAyudaDeChile()
        {
            var session = new LifeSession(RepoPacks.Content, 3, "pais.chile");
            session.SetQuietTopic(MomentTopics.Work, true);
            var presenter = new LifePresenter(session);

            var topics = presenter.StopTopics();

            Assert.Equal(MomentTopics.All, topics.Select(t => t.Id).ToArray());
            Assert.All(topics, t => Assert.DoesNotContain("ui.", t.Title));
            Assert.False(topics.Single(t => t.Id == MomentTopics.Work).Stops);
            Assert.Contains("*4141", presenter.HelpLine());
        }
    }
}
