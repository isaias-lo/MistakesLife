using System.Collections.Generic;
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
    /// <summary>D16b, la sala con vida: lo que hace cada persona del curso sale de cómo es y de lo que te pasa.</summary>
    public class ClassActivityTests
    {
        private static Character Mate(World world, int applied, int outgoing)
        {
            var mate = new Character(world.NextCharacterId(), "Javiera", "Soto", Sex.Female, world.Player.BirthDate, new Personality(50, applied, outgoing, 50, 50), new Stats(80, 80, 50));
            world.AddCharacter(mate);
            return mate;
        }

        private static World NewWorld() => new LifeSession(RepoPacks.Content, 7).World;

        /// <summary>El mismo mundo, en un mes en que la amistad te conversa.</summary>
        private static World WorldInTalkingMonth()
        {
            World world = NewWorld();
            while (((world.Date.Year * 12) + world.Date.Month) % 2 != 0)
            {
                new Simulation.WeekCycle().AdvanceWeeks(world, 1, out _);
            }

            return world;
        }

        [Fact]
        public void LaPersonaMasAplicada_LevantaLaMano_YEsUnaSola()
        {
            World world = NewWorld();
            Character[] mates = { Mate(world, 30, 20), Mate(world, 90, 20), Mate(world, 70, 20) };

            IReadOnlyList<PlaceActivity> doing = ClassActivityRules.For(world, mates, testComing: false).Mates;

            Assert.Equal(PlaceActivity.HandUp, doing[1]);
            Assert.Single(doing, a => a == PlaceActivity.HandUp);
            Assert.Equal(PlaceActivity.Write, doing[2]);
        }

        [Fact]
        public void LasDosPersonasMasSociables_ConversanEntreEllas_YUnaSolaNo()
        {
            World world = NewWorld();
            Character[] mates = { Mate(world, 90, 20), Mate(world, 30, 95), Mate(world, 30, 70), Mate(world, 30, 80) };

            IReadOnlyList<PlaceActivity> doing = ClassActivityRules.For(world, mates, testComing: false).Mates;
            IReadOnlyList<PlaceActivity> alone = ClassActivityRules.For(world, mates.Take(2).ToList(), testComing: false).Mates;

            Assert.Equal(new[] { 1, 3 }, Enumerable.Range(0, 4).Where(i => doing[i] == PlaceActivity.Talk));
            Assert.DoesNotContain(PlaceActivity.Talk, alone);
        }

        [Fact]
        public void TuAmistad_TeConversa_SalvoQueVengaUnaPrueba()
        {
            World world = WorldInTalkingMonth();
            Character[] mates = { Mate(world, 30, 20), Mate(world, 90, 20) };
            RelationshipRules.SetBond(world, world.Player, mates[0], RelationshipBond.Friend);

            var calm = ClassActivityRules.For(world, mates, testComing: false);
            var test = ClassActivityRules.For(world, mates, testComing: true);

            Assert.Equal(PlaceActivity.Talk, calm.Player);
            Assert.Equal(PlaceActivity.Talk, calm.Mates[0]);
            Assert.Equal(PlaceActivity.Write, test.Player);
            Assert.NotEqual(PlaceActivity.Talk, test.Mates[0]);
        }

        [Fact]
        public void ElMismoMes_DaSiempreLoMismo()
        {
            World world = NewWorld();
            Character[] mates = { Mate(world, 30, 95), Mate(world, 55, 20), Mate(world, 70, 80) };

            Assert.Equal(ClassActivityRules.For(world, mates, false).Mates, ClassActivityRules.For(world, mates, false).Mates);
        }
    }
}
