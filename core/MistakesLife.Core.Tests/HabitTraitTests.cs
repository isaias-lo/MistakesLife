using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Idea 40 de Vida ágil (aprobada por Isaias el 10-12-2026): cuando la costumbre decide por cómo eres,
    /// dice el rasgo que pesó en una frase (timbre "Por cómo eres" y al lado "te cuesta decir que no"), nunca con número.
    /// </summary>
    public class HabitTraitTests
    {
        private static readonly (string Name, Func<Personality, int> Value)[] Traits =
        {
            ("apertura", p => p.Openness),
            ("responsabilidad", p => p.Conscientiousness),
            ("extraversion", p => p.Extraversion),
            ("amabilidad", p => p.Agreeableness),
            ("neuroticismo", p => p.Neuroticism),
        };

        private static LifePresenter Agile(ulong seed)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            session.StartWithPace(LifePace.Agile);
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            foreach (PendingEvent pending in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(pending);
            }

            return new LifePresenter(session);
        }

        /// <summary>Una vida cuyo jugador tiene algún rasgo lejos del medio, y ese rasgo.</summary>
        private static (LifePresenter Presenter, string Trait, int Value) StrongTrait()
        {
            for (ulong seed = 1; ; seed++)
            {
                LifePresenter presenter = Agile(seed);
                Personality personality = presenter.Session.World.Player.Personality;
                (string name, Func<Personality, int> value) = Traits.OrderByDescending(t => Math.Abs(t.Value(personality) - 50)).First();
                if (Math.Abs(value(personality) - 50) >= LifePresenter.HabitTraitMargin + 5)
                {
                    return (presenter, name, value(personality));
                }
            }
        }

        [Fact]
        public void RasgoQuePeso_NombraElRasgoQueEmpujaHaciaLaOpcion()
        {
            (LifePresenter presenter, string trait, int value) = StrongTrait();
            string level = value >= 50 ? "alto" : "bajo";
            var withTrait = new EventOptionDefinition { Tendency = "jugador." + trait + " / 2" };
            var againstTrait = new EventOptionDefinition { Tendency = "(100 - jugador." + trait + ") / 2" };

            // Con el rasgo alto empuja la opción que lo suma; con el rasgo bajo, la que lo resta.
            string? pushes = value >= 50 ? presenter.HabitTraitKey(withTrait) : presenter.HabitTraitKey(againstTrait);
            string? doesNot = value >= 50 ? presenter.HabitTraitKey(againstTrait) : presenter.HabitTraitKey(withTrait);

            Assert.Equal("ui.costumbre.rasgo." + trait + "." + level, pushes);
            Assert.NotEqual(pushes, doesNot);
        }

        [Fact]
        public void RasgoQuePeso_SinRasgoEnLaTendencia_NoNombraNada()
        {
            LifePresenter presenter = Agile(3);

            Assert.Null(presenter.HabitTraitKey(new EventOptionDefinition { Tendency = "50" }));
            Assert.Null(presenter.HabitTraitKey(new EventOptionDefinition()));
            Assert.Null(presenter.HabitTraitKey(new EventOptionDefinition { Tendency = "jugador.inteligencia / 2" }));
        }

        [Fact]
        public void RasgoQuePeso_TodasLasFrasesExisten()
        {
            LifePresenter presenter = Agile(3);
            foreach ((string name, _) in Traits)
            {
                foreach (string level in new[] { "alto", "bajo" })
                {
                    string key = "ui.costumbre.rasgo." + name + "." + level;
                    Assert.NotEqual(key, presenter.Text(key));
                }
            }
        }

        [Fact]
        public void LoQueHicistePorCostumbre_DiceElRasgoQuePesoYTuAnoLoResume()
        {
            (LifePresenter presenter, string trait, int value) = StrongTrait();
            World world = presenter.Session.World;
            string needle = value >= 50 ? "jugador." + trait : "- jugador." + trait;
            EventDefinition routine = presenter.Session.Content.Events.First(e =>
                !HabitRules.StopsInAgile(e, false) && e.With == null && e.Options.Count >= 2
                && e.Options.Any(o => o.Tendency != null && o.Tendency.Contains(needle) && presenter.HabitTraitKey(o) != null));
            int option = routine.Options.FindIndex(o => o.Tendency != null && o.Tendency.Contains(needle) && presenter.HabitTraitKey(o) != null);
            string phrase = presenter.Text(presenter.HabitTraitKey(routine.Options[option])!);
            GameDate start = new GameDate((world.Date.Year - 1) * GameDate.WeeksPerYear);
            world.RecordEvent(new EventRecord(start.AddWeeks(2), routine.Id, world.PlayerId, option, null, byHabit: true));

            HabitLineView line = presenter.HabitLines(start.Year).Single();
            Assert.False(line.AsLastTime);
            Assert.Equal("Por cómo eres", line.Reason);
            Assert.Equal(phrase, line.Trait);
            Assert.Equal("Lo que más pesó: " + phrase, presenter.HabitYear(start.Year)!.TopTrait);
        }
    }
}
