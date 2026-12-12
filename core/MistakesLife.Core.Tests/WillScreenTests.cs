using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Las pantallas de tu testamento (idea 18, bocetos A, B y D): lo que dicen y de dónde sale.</summary>
    public class WillScreenTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida de 22 años en Chile, con plata y una amiga.</summary>
        private static (LifePresenter Presenter, Character Friend) Adult()
        {
            var session = new LifeSession(Content, 9, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, 22 * GameDate.WeeksPerYear, out _);
            world.Player.Money = 2000000;
            Character friend = Person(world, 23, null);
            Life.RelationshipRules.SetBond(world, world.Player, friend, RelationshipBond.Friend);
            return (new LifePresenter(session), friend);
        }

        private static Character Person(World world, int age, Character? mother)
        {
            var person = new Character(world.NextCharacterId(), "Antonia", "Prueba", Sex.Female, world.Date.AddWeeks(-age * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother?.Id };
            world.AddCharacter(person);
            return person;
        }

        private static void NoKeys(params string[] texts)
        {
            foreach (string text in texts)
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("{", text);
                Assert.DoesNotContain("fundacion.", text);
            }
        }

        [Fact]
        public void SinTestamento_TuCarpetaDiceQueSeRepartePorLeyYLasTresPartes()
        {
            (LifePresenter presenter, _) = Adult();

            WillView view = presenter.MyWill()!;

            Assert.Equal("Sin testamento", view.Stamp);
            Assert.Equal("Hacer tu testamento", view.Action);
            Assert.Equal(3, view.Parts.Count);
            Assert.Equal(1f, view.Parts.Sum(p => p.Share), 3);
            Assert.NotEmpty(view.Shares);
            NoKeys(new[] { view.Title, view.Lead, view.TotalAmount, view.PartsNote }.Concat(view.Items.Select(i => i.Label)).Concat(view.Shares.Select(s => s.Name + s.Note + s.Percent)).ToArray());
        }

        [Fact]
        public void Elegir_UnaCartaPorPersonaYFundacion_ConCuantoRecibiriaHoy()
        {
            (LifePresenter presenter, Character friend) = Adult();

            WillChoiceView free = presenter.WillChoices(1, null, string.Empty);

            WillCardView card = free.Cards.Single(c => c.PersonId == friend.Id);
            Assert.Equal("Antonia", card.Name);
            Assert.Contains(card.Facts, f => f.Text == "No hereda nada por ley");
            Assert.Equal("No hereda nada por ley: solo esta parte.", card.TotalNote);
            Assert.Contains(free.Cards, c => c.Foundation == "fundacion.ninez" && c.Facts.Count == 1);
            Assert.InRange(free.Recommended, 0, free.Cards.Count - 1);
            Assert.Equal("1 de 2", free.StepLabel);
            NoKeys(free.Cards.SelectMany(c => new[] { c.Name, c.Line, c.TotalAmount, c.TotalNote, c.PickLabel }.Concat(c.Facts.Select(f => f.Text))).Append(free.Lead).ToArray());

            // Paso 2: las mejoras, solo para quien hereda por ley siendo hijo, nieto o pareja: una amistad no.
            WillChoiceView better = presenter.WillChoices(2, friend.Id, string.Empty);
            Assert.DoesNotContain(better.Cards, c => c.PersonId == friend.Id || c.Foundation.Length > 0);
        }

        [Fact]
        public void Firmado_TuCarpetaMuestraLaFraseYAQuienElegiste()
        {
            (LifePresenter presenter, Character friend) = Adult();
            World world = presenter.Session.World;

            Assert.Single(presenter.WillForms());
            Assert.True(presenter.PrepareWill("notaria", friend.Id, string.Empty, null));
            Assert.Equal("Por firmar", presenter.MyWill()!.Stamp);
            WillRules.Sign(world, Content, world.Player);

            WillView view = presenter.MyWill()!;
            Assert.Equal("Otorgado", view.Stamp);
            Assert.Equal("“Dejo mi parte libre a Antonia, mi amistad de siempre.”", view.Quote);
            Assert.Contains(view.Shares, s => s.PersonId == friend.Id && s.Chosen);
            Assert.Empty(view.Action);
        }

        [Fact]
        public void TuMamaTeEligio_LaFichaDiceSuFraseYCuandoLaEscribio_YTuHermanoTeEscribe()
        {
            var presenter = new LifePresenter(new LifeSession(Content, 7, "pais.chile"));
            World world = presenter.Session.World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Character brother = Person(world, 25, mother);
            mother.SetFlag(InheritanceSettlement.RentsHomeFlag);
            mother.Money = 4000000;
            mother.Will = new Will(world.Date.AddWeeks(-10 * GameDate.WeeksPerYear), "notaria") { FreeToId = world.PlayerId, Reason = "acompano", AgeAtSigning = 40 };
            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, Content, mother);

            InheritanceView view = presenter.InheritanceSheet(0)!;
            Assert.True(view.ChoseYou);
            Assert.Equal("Testamento ante notario", view.WillTitle);
            Assert.StartsWith("“Dejo mi parte libre a mi ", view.WillQuote);
            Assert.EndsWith(", que me acompañó.”", view.WillQuote);
            Assert.Equal("Lo escribió tu mamá hace 10 años, cuando tenía 40.", view.WillWritten);

            // Tu hermano recibió menos: puede escribirte, y si le ofreces una parte quedan iguales.
            Assert.Contains(brother, WillRules.LeftOut(world, world.Player));
            Assert.Contains(world.Journal, j => j.CharacterId == world.PlayerId && j.TextKey == InheritanceSettlement.WillJournal);
            world.Player.Money = 4000000;
            decimal before = brother.Money;
            decimal given = WillRules.ShareWithLeftOut(world, world.Player, brother);
            Assert.True(given > 0);
            Assert.Equal(before + given, brother.Money);
            Assert.Empty(WillRules.LeftOut(world, world.Player));
        }
    }
}
