using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D8-5b: cuando cuesta, exámenes de los dos, caminos con precio e intentos que resultan según la edad.</summary>
    public class FertilityTreatmentTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        private static LifeSession Couple(ulong seed = 5, int age = 33)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            World world = session.World;
            Character player = world.Player;
            if (FertilityRules.Partner(world, player) == null || FertilityRules.Partner(world, player)!.Sex == player.Sex)
            {
                if (player.PartnerId.HasValue)
                {
                    Run(world, "jugador.terminar_pareja()");
                }

                Run(world, player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')");
            }

            CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
            player.Money = 20_000_000;
            player.HealthPlanId = null;
            FertilityRules.StartTrying(world, Content, player);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void Examenes_SinDificultad_SalenNormales_YConDificultad_LaMedicaDiceDonde()
        {
            World world = Couple().World;
            Character player = world.Player;
            player.ClearFlag(FertilityRules.HardFlag);
            Assert.Null(FertilityTreatmentRules.Finding(player));
            Assert.Equal(FertilityTreatmentRules.NormalFinding, FertilityTreatmentRules.Examine(world, Content, player));

            World other = Couple(seed: 6).World;
            other.Player.SetFlag(FertilityRules.HardFlag);
            string finding = FertilityTreatmentRules.Examine(other, Content, other.Player);
            Assert.Contains(finding, FertilityTreatmentRules.Findings);
            Assert.Equal(finding, FertilityTreatmentRules.Finding(other.Player));
        }

        [Fact]
        public void LaClinica_CobraAlDecidir_YElIntentoLlegaDespuesDeLaEspera()
        {
            World world = Couple().World;
            Character player = world.Player;
            decimal before = player.Money;
            FertilityTreatment treatment = FertilityTreatmentRules.Start(world, Content, player, "tratamiento.chile.particular");

            Assert.True(player.Money < before);
            Assert.NotNull(treatment.NextAttempt);
            FertilityTreatmentRules.Month(world, Content, player);
            Assert.Equal(0, treatment.Attempts);

            new WeekCycle().AdvanceWeeks(world, treatment.NextAttempt!.Value.TotalWeeks - world.Date.TotalWeeks);
            FertilityTreatmentRules.Month(world, Content, player);
            Assert.True(player.Pregnancy != null || (player.FertilityTreatment?.Failed == true && FertilityTreatmentRules.Step(player) == FertilityTreatmentRules.FailedStep));
        }

        [Fact]
        public void LaEdadPesa_EnCadaIntento()
        {
            FertilityCareDefinition care = Content.FertilityCare("pais.chile")!;
            Assert.True(FertilityDefinition.ForAge(care.InVitroSuccess, 32) > FertilityDefinition.ForAge(care.InVitroSuccess, 41) * 3);
            Assert.True(FertilityDefinition.ForAge(care.InVitroSuccess, 36) > FertilityDefinition.ForAge(care.InseminationSuccess, 36));
        }

        [Fact]
        public void ConIsapre_NoHayCaminosDeFonasa()
        {
            World world = Couple().World;
            Assert.Contains(FertilityTreatmentRules.Paths(world, Content, world.Player), p => p.Id == "tratamiento.chile.publico");
            HealthCareDefinition health = Economy.HealthCareRules.RulesFor(Content, world.Player)!;
            world.Player.HealthPlanId = health.Plans.First().Id;
            Assert.DoesNotContain(FertilityTreatmentRules.Paths(world, Content, world.Player), p => p.Id == "tratamiento.chile.publico" || p.Id == "tratamiento.chile.pad");
            Assert.Contains(FertilityTreatmentRules.Paths(world, Content, world.Player), p => p.Id == "tratamiento.chile.particular");
        }

        [Fact]
        public void DejarDeBuscar_TerminaElTratamiento_YElTratamientoSeGuarda()
        {
            LifeSession session = Couple();
            World world = session.World;
            FertilityTreatmentRules.Start(world, Content, world.Player, "tratamiento.chile.particular");
            world.Player.FertilityTreatment!.Attempts = 2;

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            FertilityTreatment copy = loaded.World.Player.FertilityTreatment!;
            Assert.Equal("tratamiento.chile.particular", copy.PathId);
            Assert.Equal(2, copy.Attempts);
            Assert.Equal(world.Player.FertilityTreatment.NextAttempt!.Value.TotalWeeks, copy.NextAttempt!.Value.TotalWeeks);

            FertilityRules.StopTrying(world.Player);
            Assert.Null(world.Player.FertilityTreatment);
        }
    }
}
