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
    /// <summary>La casa heredada en comunidad (herencia F2c-3): se decide en la notaría con los demás herederos.</summary>
    public class InheritedHomeTests
    {
        /// <summary>
        /// Una vida de Chile con el jugador de 25 años y una hermana de 28; la mamá es dueña de la casa de la familia y
        /// muere con $1.000.000 en la cuenta; su viudo (el papá) también hereda.
        /// </summary>
        private static (World World, Character Mother, Character Sister) Family(decimal money = 1000000)
        {
            ContentDatabase content = RepoPacks.Content;
            var session = new LifeSession(content, 7, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, 25 * GameDate.WeeksPerYear, out _);
            Character mother = world.GetCharacter(world.Player.MotherId!.Value);
            var sister = new Character(world.NextCharacterId(), "Ana", "Prueba", Sex.Female, world.Player.BirthDate.AddWeeks(-3 * GameDate.WeeksPerYear),
                new Personality(50, 50, 50, 50, 50), new Stats(80, 80, 50)) { Residence = world.Player.Residence, MotherId = mother.Id };
            world.AddCharacter(sister);
            mother.SetFlag(InheritanceSettlement.OwnsHomeFlag);
            mother.Money = money;
            mother.Die(world.Date);
            InheritanceSettlement.Settle(world, content, mother);
            return (world, mother, sister);
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, RepoPacks.Content, world.Player, null, readOnly: false));

        [Fact]
        public void ConMasHerederos_TuParteDeLaCasaQuedaPorDecidirYLaPlataSigueSuCamino()
        {
            (World world, Character _, Character sister) = Family();

            InheritanceRecord record = world.Player.Inheritances.Last();
            Assert.True(record.Home > 0);
            Assert.True(record.HomeShare > 0);
            Assert.True(record.HomeShare < record.YourShare);
            Assert.True(world.Player.InheritedHomeShare > 0);
            Assert.True(world.Player.HasFlag(InheritedHomeRules.PendingFlag));
            Assert.Same(record, InheritedHomeRules.Pending(world.Player));
            // Primero quien recibió más: tu papá, el viudo (cónyuge con el doble); después tu hermana.
            var coHeirs = InheritedHomeRules.CoHeirs(world, world.Player);
            Assert.Equal(world.Player.FatherId, coHeirs[0].Id);
            Assert.Contains(coHeirs, c => c.Id == sister.Id);
        }

        /// <summary>
        /// Con décadas de inflación en Argentina los montos llegan a los cientos de billones de pesos (aquí se exagera solo la plata, para que la prueba sea corta): repartir la casa
        /// botaba el juego por multiplicar dos montos así.
        /// </summary>
        [Fact]
        public void ConMontosEnormesPorLaInflacion_LaHerenciaSeReparteIgual()
        {
            (World world, Character _, Character _) = Family(100000000000000000000000m);

            InheritanceRecord record = world.Player.Inheritances.Last();
            Assert.True(record.HomeShare > 0);
            Assert.True(record.HomeShare < record.YourShare);
        }

        [Fact]
        public void VenderEnLaNotaria_TePagaTuParteYCierraLaDecision()
        {
            (World world, Character _, Character _) = Family();
            InheritanceRecord record = world.Player.Inheritances.Last();
            decimal before = world.Player.Money;

            Run(world, "jugador.decidir_casa_heredada('vender')");

            Assert.Equal(before + record.HomeShare, world.Player.Money, 0);
            Assert.Equal(0m, world.Player.InheritedHomeShare);
            Assert.Equal(InheritedHomeRules.Sell, record.HomeChoice);
            Assert.False(world.Player.HasFlag(InheritedHomeRules.PendingFlag));
            Assert.Empty(InheritedHomeRules.CoHeirs(world, world.Player));
            Assert.Contains(world.Journal, e => e.CharacterId == world.PlayerId && e.TextKey == "diario.herencia.casa.vender");
        }

        [Fact]
        public void ConservarLaCasa_NoTePagaYTuParteSeHeredaAlMorir()
        {
            (World world, Character _, Character _) = Family();
            decimal before = world.Player.Money;
            decimal kept = world.Player.InheritedHomeShare;

            Run(world, "jugador.decidir_casa_heredada('conservar')");

            Assert.Equal(before, world.Player.Money);
            Assert.Equal(kept, world.Player.InheritedHomeShare);
            Assert.Equal(InheritedHomeRules.Keep, world.Player.Inheritances.Last().HomeChoice);

            world.Player.Die(world.Date);
            InheritanceSettlement.Settle(world, RepoPacks.Content, world.Player);
            Assert.Equal(0m, world.Player.InheritedHomeShare);
        }

        [Fact]
        public void DecisionQueNoExiste_EsUnError()
        {
            (World world, Character _, Character _) = Family();

            Assert.Throws<ScriptException>(() => Run(world, "jugador.decidir_casa_heredada('regalarla')"));
            Assert.True(world.Player.HasFlag(InheritedHomeRules.PendingFlag));
        }

        [Fact]
        public void Paquetes_LaNotariaTieneLugarYQuienQuiereVender()
        {
            EventDefinition notary = RepoPacks.Content.GetEvent("evento.herencia.notaria");
            Assert.Equal("lugar.notaria", notary.Place);
            Assert.Equal("coheredero", notary.With);
            Assert.Equal(3, notary.Options.Count);
        }
    }
}
