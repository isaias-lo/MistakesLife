using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-5b-2: congelar óvulos (con su cuota mensual) y usarlos después en un in vitro con la edad que tenía.</summary>
    public class FertilityFreezeTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        private static World Woman(int age)
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                if (world.Player.Sex != Sex.Female)
                {
                    continue;
                }

                new WeekCycle().AdvanceWeeks(world, (age * GameDate.WeeksPerYear) + 2);
                if (!world.Player.IsAlive)
                {
                    continue;
                }

                world.Player.Money = 20_000_000;
                world.Player.HealthPlanId = null;
                return world;
            }

            throw new InvalidOperationException("Ninguna partida con una mujer viva.");
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void CongelarOvulos_CobraYDejaLaCuotaMensual_ConLaEdadQueTenia()
        {
            World world = Woman(33);
            Character player = world.Player;
            decimal before = player.Money;

            Run(world, "jugador.congelar_ovulos()");

            Assert.True(player.Money < before);
            Assert.Equal(player.AgeInYears(world.Date), FertilityTreatmentRules.FrozenAge(Content, player));
            Assert.Equal("servicio.criopreservacion.mantencion", player.Services["servicio.criopreservacion"]);
            Assert.Contains(world.Journal, j => j.CharacterId == player.Id && j.TextKey == FertilityTreatmentRules.FrozenJournal);
        }

        [Fact]
        public void ConOvulosCongelados_ElInVitroResultaComoALaEdadDeCongelarlos_PeroLaInseminacionNo()
        {
            // Una mujer de 41 que congeló sus óvulos a los 32 (la marca es la que deja jugador.congelar_ovulos()).
            World world = Woman(41);
            Character current = world.Player;
            int frozenAt = 32;
            current.SetFlag(FertilityTreatmentRules.FrozenFlagPrefix + frozenAt);
            ServiceRules.Contract(Content, current, "servicio.criopreservacion.mantencion");
            if (current.PartnerId.HasValue)
            {
                Run(world, "jugador.terminar_pareja()");
            }

            Run(world, "jugador.formar_pareja('masculino')");
            FertilityCareDefinition care = Content.FertilityCare("pais.chile")!;
            FertilityPathDefinition inVitro = care.Paths.First(p => p.Id == "tratamiento.chile.particular");
            FertilityPathDefinition insemination = care.Paths.First(p => p.Id == "tratamiento.chile.publico");

            Assert.Equal(FertilityDefinition.ForAge(care.InVitroSuccess, frozenAt), FertilityTreatmentRules.SuccessChance(world, Content, current, inVitro));
            Assert.True(FertilityTreatmentRules.SuccessChance(world, Content, current, inVitro) > FertilityDefinition.ForAge(care.InVitroSuccess, current.AgeInYears(world.Date)));
            Assert.Equal(FertilityDefinition.ForAge(care.InseminationSuccess, current.AgeInYears(world.Date)), FertilityTreatmentRules.SuccessChance(world, Content, current, insemination));
        }

        [Fact]
        public void SiDejaDePagarLaMantencion_LaClinicaDescartaLosOvulos()
        {
            World world = Woman(33);
            Character player = world.Player;
            Run(world, "jugador.congelar_ovulos()");
            Assert.NotNull(FertilityTreatmentRules.FrozenAge(Content, player));

            ServiceRules.Cancel(player, "servicio.criopreservacion");
            Assert.Null(FertilityTreatmentRules.FrozenAge(Content, player));
        }
    }
}
