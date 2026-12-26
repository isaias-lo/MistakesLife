using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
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
    /// <summary>D8-5b-2: dos mamás con semen de donante, y dos papás que en Chile solo tienen la adopción.</summary>
    public class FertilityDonorTests
    {
        private static readonly ContentDatabase Content = RepoPacks.Content;

        /// <summary>Una pareja del mismo sexo de 32 años que vive junta y busca un hijo (prueba semillas hasta que el jugador sea de ese sexo).</summary>
        private static World SameSexCouple(Sex sex)
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var session = new LifeSession(Content, seed, "pais.chile");
                World world = session.World;
                if (world.Player.Sex != sex)
                {
                    continue;
                }

                new WeekCycle().AdvanceWeeks(world, (32 * GameDate.WeeksPerYear) + 2);
                Character player = world.Player;
                if (!player.IsAlive)
                {
                    continue;
                }

                if (player.PartnerId.HasValue)
                {
                    Run(world, "jugador.terminar_pareja()");
                }

                Run(world, sex == Sex.Female ? "jugador.formar_pareja('femenino')" : "jugador.formar_pareja('masculino')");
                CoupleRules.SetStage(world, player, CoupleStage.LivingTogether);
                player.Money = 40_000_000;
                player.HealthPlanId = null;
                FertilityRules.StartTrying(world, Content, player);
                return world;
            }

            throw new InvalidOperationException("Ninguna partida con ese sexo.");
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static bool Is(World world, string condition) =>
            Expression.Parse(condition).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsBool("prueba");

        /// <summary>Hace intentos del tratamiento hasta que uno resulte (pagando otro cada vez).</summary>
        private static void TryUntilPregnant(World world, Character player)
        {
            for (int i = 0; i < 40 && player.Pregnancy == null; i++)
            {
                FertilityTreatment treatment = player.FertilityTreatment!;
                if (treatment.Failed)
                {
                    FertilityTreatmentRules.Retry(world, Content, player);
                }

                new WeekCycle().AdvanceWeeks(world, Math.Max(1, treatment.NextAttempt!.Value.TotalWeeks - world.Date.TotalWeeks));
                FertilityTreatmentRules.Month(world, Content, player);
            }

            Assert.NotNull(player.Pregnancy);
        }

        [Fact]
        public void DosMamas_SinElegirQuienLoLleva_NoHayTratamiento_YSoloVenCaminosConDonante()
        {
            World world = SameSexCouple(Sex.Female);
            Character player = world.Player;

            Assert.True(Is(world, "jugador.dos_mamas"));
            Assert.Null(FertilityRules.Carrier(world, player));
            Assert.Null(FertilityRules.TreatmentCarrier(world, player));
            Assert.Throws<InvalidOperationException>(() => FertilityTreatmentRules.Start(world, Content, player, "tratamiento.chile.particular_donante"));
            Assert.All(FertilityTreatmentRules.Paths(world, Content, player), p => Assert.EndsWith("_donante", p.Id, StringComparison.Ordinal));
            Assert.Contains(FertilityTreatmentRules.Paths(world, Content, player), p => p.Id == "tratamiento.chile.inseminacion_donante");
        }

        [Fact]
        public void DosMamas_LaQueEligen_QuedaEmbarazada_YLasDosSonMamasDeLaGuagua()
        {
            World world = SameSexCouple(Sex.Female);
            Character player = world.Player;
            Character partner = FertilityRules.Partner(world, player)!;

            Run(world, "jugador.elegir_gestante('pareja')");
            Assert.True(Is(world, "jugador.gestante_elegida"));
            Assert.Equal(partner, FertilityRules.TreatmentCarrier(world, player));

            FertilityTreatmentRules.Start(world, Content, player, "tratamiento.chile.particular_donante");
            TryUntilPregnant(world, player);
            Assert.Equal(partner.Id, player.Pregnancy!.CarrierId);
            Assert.True(Is(world, "jugador.embarazo_dos_mamas"));

            Character child = FertilityRules.GiveBirth(world, Content, player, FertilityRules.MotherFirst)!;
            Assert.Equal(partner.Id, child.MotherId);
            Assert.Equal(player.Id, child.SecondParentId);
            Assert.Null(child.FatherId);
            // Primero el apellido de quien la tuvo, después el de la otra mamá.
            Assert.StartsWith(partner.LastName.Split(' ')[0] + " " + player.LastName.Split(' ')[0], child.LastName, StringComparison.Ordinal);
        }

        [Fact]
        public void DosMamas_SiLoLlevaElJugador_LaEdadQuePesaEsLaSuya()
        {
            World world = SameSexCouple(Sex.Female);
            Character player = world.Player;
            Run(world, "jugador.elegir_gestante('yo')");
            Assert.Equal(player, FertilityRules.TreatmentCarrier(world, player));

            FertilityPathDefinition path = FertilityTreatmentRules.Paths(world, Content, player).First(p => p.Id == "tratamiento.chile.inseminacion_donante");
            double expected = FertilityDefinition.ForAge(Content.FertilityCare("pais.chile")!.InseminationSuccess, player.AgeInYears(world.Date));
            Assert.Equal(expected, FertilityTreatmentRules.SuccessChance(world, Content, player, path));
        }

        [Fact]
        public void DosPapas_NoTienenTratamiento_SoloLaAdopcion()
        {
            World world = SameSexCouple(Sex.Male);
            Character player = world.Player;

            Assert.True(Is(world, "jugador.dos_papas"));
            Assert.Null(FertilityRules.TreatmentCarrier(world, player));
            Assert.Throws<InvalidOperationException>(() => FertilityRules.ChooseCarrier(world, player, FertilityRules.CarrierSelf));
            Run(world, "jugador.elegir_gestante('yo')");
            Assert.Null(FertilityRules.TreatmentCarrier(world, player));
            EventDefinition moment = Content.GetEvent("evento.chile.fertilidad.dos_papas");
            Assert.Contains(moment.Options, o => o.Effects.Any(e => e.Contains("buscando_adopcion", StringComparison.Ordinal)));
        }

        [Fact]
        public void HombreYMujer_NoVenLosCaminosConDonante()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (33 * GameDate.WeeksPerYear) + 2);
            Character player = world.Player;
            if (player.PartnerId.HasValue)
            {
                Run(world, "jugador.terminar_pareja()");
            }

            Run(world, player.Sex == Sex.Female ? "jugador.formar_pareja('masculino')" : "jugador.formar_pareja('femenino')");
            player.HealthPlanId = null;
            Assert.DoesNotContain(FertilityTreatmentRules.Paths(world, Content, player), p => p.Id.EndsWith("_donante", StringComparison.Ordinal));
        }
    }
}
