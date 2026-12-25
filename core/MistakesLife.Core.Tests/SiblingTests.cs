using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Hermanos de rivales a aliados (idea 33 de las pantallas de tu familia).</summary>
    public class SiblingTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida chilena que nace con al menos un hermano mayor, al nacer.</summary>
        private static (World World, Character Sibling) WithSibling()
        {
            for (ulong seed = 1; ; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                if (SiblingRules.All(session.World, session.World.Player).Count > 0)
                {
                    return (session.World, SiblingRules.All(session.World, session.World.Player)[0]);
                }
            }
        }

        private static bool Check(World world, Character person, string condition) =>
            Expression.Parse(condition).IsTrue(new EventScope(world, Content, world.Player, null, readOnly: true, person));

        private static void Apply(World world, string eventId, int option, Character person)
        {
            EventDefinition ev = Content.GetEvent(eventId);
            var scope = new EventScope(world, Content, world.Player, null, readOnly: false, person);
            foreach (string effect in ev.Options[option].Effects)
            {
                Effect.Parse(effect).Apply(scope);
            }
        }

        [Fact]
        public void Hermanos_AlEmpezar_SeToleran()
        {
            (World world, Character sibling) = WithSibling();
            Assert.Equal(SiblingStage.Tolerate, SiblingRules.Stage(world, world.Player, sibling));
            Assert.True(Check(world, sibling, "persona.hito_hermano == 'se_toleran'"));
        }

        [Fact]
        public void Hermanos_SonElRolHermano_DeMomentosYMensajito()
        {
            (World world, Character sibling) = WithSibling();
            Assert.Contains(ChatSystem.PeopleAs(world, world.Player, "hermano", 0), p => p.Id == sibling.Id);
        }

        [Fact]
        public void VengarseDosVeces_Compiten_YNoTeCubre()
        {
            (World world, Character sibling) = WithSibling();
            Apply(world, "evento.hermanos.cuaderno", 2, sibling);
            Apply(world, "evento.hermanos.cuaderno", 2, sibling);
            Assert.Equal(SiblingStage.Compete, SiblingRules.Stage(world, world.Player, sibling));
            Assert.False(Check(world, sibling, "persona.hito_hermano == 'aliados'"));
            Assert.Contains(world.Journal, e => e.TextKey == "diario.hermanos.pelea");
        }

        [Fact]
        public void TeQuiereYTeTieneConfianza_SonAliados()
        {
            (World world, Character sibling) = WithSibling();
            Relationship theirs = RelationshipRules.Edit(world, sibling, world.Player);
            theirs.Affection = 80;
            theirs.Trust = 70;
            theirs.Resentment = 0;
            Assert.Equal(SiblingStage.Allies, SiblingRules.Stage(world, world.Player, sibling));
            Assert.True(Check(world, sibling, "persona.hito_hermano == 'aliados'"));
        }

        [Fact]
        public void TeQuiereSinConfianza_NoSonAliadosTodavia()
        {
            (World world, Character sibling) = WithSibling();
            Relationship theirs = RelationshipRules.Edit(world, sibling, world.Player);
            theirs.Affection = 90;
            theirs.Trust = 40;
            Assert.Equal(SiblingStage.Tolerate, SiblingRules.Stage(world, world.Player, sibling));
        }

        [Fact]
        public void NoEsHermano_HitoEsNada()
        {
            (World world, _) = WithSibling();
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Assert.True(Check(world, mother, "persona.hito_hermano == nada"));
        }
    }
}
