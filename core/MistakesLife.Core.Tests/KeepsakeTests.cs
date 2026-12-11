using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>El recuerdo de la familia (herencia, idea 13): un objeto de quien murió que queda en tu pieza.</summary>
    public class KeepsakeTests
    {
        private static World Adult(ulong seed = 7, int years = 25)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, years * GameDate.WeeksPerYear, out _);
            return world;
        }

        private static Character Relative(World world, int age, Character? mother)
        {
            var person = new Character(world.NextCharacterId(), "Prueba", "Prueba", Sex.Female, world.Date.AddWeeks(-age * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother?.Id };
            world.AddCharacter(person);
            return person;
        }

        private static bool Check(World world, string condition) =>
            Expression.Parse(condition).IsTrue(new EventScope(world, RepoPacks.Content, world.Player, null, readOnly: true));

        [Fact]
        public void TuMamaMayor_TeQuiereMasQueATuHermana_TeQuedaUnRecuerdoEnTuPieza()
        {
            // Con 40 años, tu mamá tiene más de 50.
            World world = Adult(years: 40);
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            Assert.True(mother.AgeInYears(world.Date) >= KeepsakeRules.MinAge);
            Character sister = Relative(world, 43, mother);
            Life.RelationshipRules.Edit(world, mother, world.Player).Affection = 95;
            Life.RelationshipRules.Edit(world, mother, sister).Affection = 20;
            Assert.True(Check(world, "jugador.recuerdo_heredado == nada"));

            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, RepoPacks.Content, mother);

            string keepsake = world.Player.Inheritances.Last().Keepsake;
            Assert.Contains(keepsake, KeepsakeRules.All);
            Assert.True(Check(world, $"jugador.recuerdo_heredado == '{keepsake}'"));
        }

        [Fact]
        public void SiQuiereMasATuHermana_ElRecuerdoNoEsTuyo()
        {
            World world = Adult();
            Character grandmother = Relative(world, 80, null);
            Character aunt = Relative(world, 50, grandmother);
            Life.RelationshipRules.Edit(world, grandmother, aunt).Affection = 95;

            Assert.Equal(string.Empty, KeepsakeRules.For(world, grandmother, world.Player, aunt));
            Assert.Contains(KeepsakeRules.For(world, grandmother, aunt, aunt), KeepsakeRules.All);
        }

        [Fact]
        public void QuienMurioJoven_NoDejaObjetosDeLosDeAntes()
        {
            World world = Adult();
            Character young = Relative(world, 40, null);

            Assert.Equal(string.Empty, KeepsakeRules.For(world, young, world.Player, world.Player));
        }

        [Fact]
        public void ElMismoRecuerdo_SaleSiempreIgualParaLaMismaPartida()
        {
            World first = Adult(11);
            World second = Adult(11);
            Character a = Relative(first, 75, null);
            Character b = Relative(second, 75, null);

            Assert.Equal(KeepsakeRules.For(first, a, first.Player, first.Player), KeepsakeRules.For(second, b, second.Player, second.Player));
        }

        [Fact]
        public void Paquetes_CadaRecuerdoTieneSuObjetoEnLaPieza()
        {
            foreach (string id in new[] { "escena.casa.recuerdo_herencia", "escena.casa.maquina_coser", "escena.casa.radio_antigua" })
            {
                Assert.Contains(RepoPacks.Content.SceneObjects, o => o.Id == id);
            }
        }
    }
}
