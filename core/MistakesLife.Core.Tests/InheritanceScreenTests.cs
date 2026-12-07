using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La ficha "Lo que heredaste" (herencia F2c-2): lo que dice, de dónde sale y dónde se abre.</summary>
    public class InheritanceScreenTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Muere la mamá de una guagua en Chile, con plata y su fondo de pensión.</summary>
        private static (LifePresenter Presenter, Character Mother) MotherDies()
        {
            var presenter = new LifePresenter(new LifeSession(Content, 7, "pais.chile"));
            World world = presenter.Session.World;
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            mother.SetFlag(InheritanceSettlement.RentsHomeFlag);
            mother.Money = 3000000;
            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, Content, mother);
            return (presenter, mother);
        }

        private static void NoKeys(InheritanceView view)
        {
            foreach (string text in new[] { view.Title, view.When, view.DeceasedLine, view.Stamp, view.YourLabel, view.YourAmount, view.Others, view.HeldNote, view.WillQuote }
                .Concat(view.Items.Select(i => i.Label)).Concat(view.Shares.Select(s => s.Label)))
            {
                Assert.DoesNotContain("ui.", text);
                Assert.DoesNotContain("{", text);
            }
        }

        [Fact]
        public void TuMamaMuereCuandoEresGuagua_LaFichaDiceQuienLoGuardaYComoSeRepartio()
        {
            (LifePresenter presenter, Character mother) = MotherDies();

            InheritanceView view = presenter.InheritanceSheet(0)!;

            Assert.Equal("Lo que heredaste", view.Title);
            Assert.Equal(mother.Id, view.DeceasedId);
            Assert.StartsWith("Tu mamá · murió en ", view.DeceasedLine);
            Assert.Equal("Guardada hasta tus 18", view.Stamp);
            Assert.Contains("tu papá", view.HeldNote);
            Assert.Contains(view.Items, i => i.Label == "Su cuenta y sus ahorros" && !i.Debt);
            Assert.Contains(view.Shares, s => s.You && s.Label == "Tú");
            Assert.Contains(view.Shares, s => !s.You && s.Label == "Tu papá");
            Assert.Equal(1f, view.Shares.Sum(s => s.Share), 3);
            Assert.False(view.HasWill);
            NoKeys(view);
            Assert.Null(presenter.InheritanceSheet(1));
        }

        [Fact]
        public void ConTestamento_ElSobreDiceAQuienEligio()
        {
            (LifePresenter presenter, Character mother) = MotherDies();
            Character player = presenter.Session.World.Player;
            InheritanceRecord record = player.Inheritances[0];
            record.HadWill = true;
            record.ChosenId = player.Id;

            InheritanceView view = presenter.InheritanceSheet(0)!;

            Assert.True(view.ChoseYou);
            Assert.Equal("Testamento ante notario", view.WillTitle);
            Assert.Contains(player.Sex == Sex.Female ? "mi hija" : "mi hijo", view.WillQuote);
            Assert.Equal("Tu parte y lo que te dejó", view.YourLabel);
            NoKeys(view);
        }

        [Fact]
        public void LaHerencia_QuedaEnTuCarpetaYLlegaAdjuntaAlCorreoDeLaNotaria()
        {
            (LifePresenter presenter, _) = MotherDies();
            World world = presenter.Session.World;

            PaperSystem.Update(world, Content, world.Player);

            int index = world.Player.Papers.FindIndex(p => p.Kind == PaperRules.Inheritance);
            Assert.True(index >= 0);
            PaperView paper = presenter.Paper(index);
            Assert.Equal("Lo que heredaste", paper.Title);
            Assert.Equal("dinero", paper.Group);
            Assert.Equal("Guardada hasta tus 18", paper.Stamp);
            Assert.Equal(MailDefinition.InheritanceAttachment, Content.Mail("correo.estado.herencia")!.Attachment);
        }

        [Fact]
        public void LasDeudasSeComieronTodo_ElTimbreDiceSinBienes()
        {
            (LifePresenter presenter, _) = MotherDies();
            InheritanceRecord record = presenter.Session.World.Player.Inheritances[0];
            record.Debts = record.Assets + 1000000;
            record.YourShare = 0;

            InheritanceView view = presenter.InheritanceSheet(0)!;

            Assert.Equal("Sin bienes", view.Stamp);
            Assert.True(view.StampBad);
            Assert.Equal("No te tocó nada", view.YourLabel);
            Assert.StartsWith("Las deudas eran más", view.YourNote);
        }
    }
}
