using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Herencia F2c-2b (boceto C, aprobado por Isaias el 06-12-2026): si tienes plata antes de los 18, la vida te
    /// cuenta de dónde viene; y en Vida ágil el trámite de la posesión efectiva lo hace tu costumbre.
    /// </summary>
    public class MoneyStoryTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile que llega a los <paramref name="years"/> años sin momentos pendientes.</summary>
        private static LifePresenter LiveTo(int years)
        {
            var session = new LifeSession(Content, 7, "pais.chile");
            session.TimeMachine.Enabled = false;
            Advance(session.World, years);
            return new LifePresenter(session);
        }

        private static void Advance(World world, int years)
        {
            var cycle = new WeekCycle();
            while (world.Player.AgeInYears(world.Date) < years)
            {
                cycle.AdvanceWeeks(world, (years * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
                foreach (PendingEvent pending in world.PendingEvents.ToList())
                {
                    world.RemovePendingEvent(pending);
                }
            }
        }

        private static Character MotherDies(World world)
        {
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            mother.SetFlag(InheritanceSettlement.RentsHomeFlag);
            mother.Money = 3000000;
            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, Content, mother);
            return mother;
        }

        private static void NoKeys(MoneyStoryView story)
        {
            foreach (string text in new[] { story.Title, story.Lead, story.Note, story.YoursLabel, story.Amount, story.Source }
                .Concat(story.Lines.SelectMany(l => new[] { l.Age, l.Text })))
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("{", text);
            }
        }

        [Fact]
        public void SinHerenciaDeNino_NoHayHistoriaQueContar()
        {
            var presenter = new LifePresenter(new LifeSession(Content, 7, "pais.chile"));

            Assert.Null(presenter.MoneyStory());
        }

        [Fact]
        public void MuereTuMamaCuandoEresNino_LaHistoriaCuentaLaSeparacionQuienLoAdministraYCuandoEsTuyo()
        {
            LifePresenter presenter = LiveTo(4);
            World world = presenter.Session.World;
            world.WriteJournal(world.Player.Id, LifePresenter.ParentsSplitJournal);
            MotherDies(world);

            MoneyStoryView story = presenter.MoneyStory()!;

            Assert.Equal("Tu plata tiene historia", story.Title);
            Assert.StartsWith("A los 18 tendrás $", story.Lead);
            Assert.False(story.Delivered);
            Assert.Equal(3, story.Lines.Count);
            Assert.Equal("Tus papás se separan.", story.Lines[0].Text);
            Assert.Equal("4 años", story.Lines[1].Age);
            Assert.StartsWith("Muere tu mamá ", story.Lines[1].Text);
            Assert.Contains("lo administra por ti hasta que cumplas 18", story.Lines[1].Text);
            Assert.Equal(world.Player.MotherId, story.Lines[1].PersonId);
            Assert.True(story.Lines[2].Yours);
            Assert.Equal("18 años", story.Lines[2].Age);
            Assert.StartsWith("Herencia de tu mamá ", story.Source);
            Assert.Equal(0, story.InheritanceIndex);
            NoKeys(story);
        }

        [Fact]
        public void ConTestamentoFirmadoEnVida_LaHistoriaParteEnLaNotaria()
        {
            LifePresenter presenter = LiveTo(4);
            World world = presenter.Session.World;
            Character player = world.Player;
            Character mother = MotherDies(world);
            InheritanceRecord record = player.Inheritances[0];
            record.ChosenId = player.Id;
            record.Will = new Will(player.BirthDate.AddWeeks(2 * GameDate.WeeksPerYear), "notaria") { FreeToId = player.Id };

            MoneyStoryView story = presenter.MoneyStory()!;

            Assert.Equal("2 años", story.Lines[0].Age);
            Assert.Equal("Tu mamá " + mother.FirstName + " firma su testamento en la notaría: su parte libre, para ti.", story.Lines[0].Text);
            Assert.Contains("en su testamento te elige a ti", story.Lines[1].Text);
            NoKeys(story);
        }

        [Fact]
        public void AlCumplir18_EmpiezasConLoQueHeredaste()
        {
            LifePresenter presenter = LiveTo(17);
            World world = presenter.Session.World;
            MotherDies(world);
            Advance(world, 18);
            InheritanceSettlement.ReleaseHeld(world, world.Player);
            Assert.Equal(0, world.Player.HeldInheritance);

            MoneyStoryView story = presenter.MoneyStory()!;

            Assert.True(story.Delivered);
            Assert.StartsWith("Empiezas con $", story.Lead);
            Assert.Equal("Cumples 18 y pasa a tu cuenta. Es tuyo.", story.Lines.Last().Text);
            Assert.Equal("Tu cuenta al cumplir 18", story.YoursLabel);
            NoKeys(story);
        }

        [Fact]
        public void TuAbuelaTeDejaSuParteLibreSiendoNino_LaGuardaQuienTeCriaYTienesSuFicha()
        {
            LifePresenter presenter = LiveTo(10);
            World world = presenter.Session.World;
            Character player = world.Player;
            Character mother = world.GetCharacter(player.MotherId!.Value);
            var grandma = new Character(world.NextCharacterId(), "Rosa", "Prueba", Sex.Female, world.Date.AddWeeks(-70 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = player.Residence };
            world.AddCharacter(grandma);
            mother.MotherId = grandma.Id;

            grandma.Money = 10000000;
            grandma.Will = new Will(player.BirthDate.AddWeeks(6 * GameDate.WeeksPerYear), "notaria") { FreeToId = player.Id };
            decimal before = player.Money;
            grandma.Die(world.Date);
            InheritanceSettlement.Settle(world, Content, grandma);

            Assert.Equal(before, player.Money);
            Assert.True(player.HeldInheritance > 0);
            InheritanceRecord record = Assert.Single(player.Inheritances);
            Assert.True(record.HeldUntilAdult);
            Assert.Equal(player.Id, record.ChosenId);
            Assert.True(record.YourShare > 0);
            MoneyStoryView story = presenter.MoneyStory()!;
            Assert.Equal("6 años", story.Lines[0].Age);
            Assert.StartsWith("Tu abuela Rosa firma su testamento", story.Lines[0].Text);
            NoKeys(story);
        }

        [Fact]
        public void LaPosesionEfectiva_EnVidaAgilLaHaceTuCostumbre_EnVidaIntensaLaDecidesTu()
        {
            EventDefinition proceedings = Content.GetEvent("evento.chile.posesion_efectiva");

            Assert.False(HabitRules.StopsInAgile(proceedings, false));
        }
    }
}
