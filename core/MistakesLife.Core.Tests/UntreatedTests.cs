using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Lo que se deja pasar no se olvida (B3, 27-12-2026).</summary>
    public class UntreatedTests
    {
        private static World Adult(ulong seed)
        {
            World world = new LifeSession(RepoPacks.Content, seed, "pais.chile").World;
            new WeekCycle().AdvanceWeeks(world, (40 * GameDate.WeeksPerYear) + 2);
            world.Player.Stats.Health = 80;
            return world;
        }

        [Fact]
        public void Resfrio_DejadoPasar_CasiSiempreSePasaSolo()
        {
            int healed = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                World world = Adult(seed);
                UntreatedRules.Ignore(world, RepoPacks.Content, world.Player, "diagnostico.resfrio");
                UntreatedRules.Month(world, RepoPacks.Content, world.Player);
                healed += world.Player.Untreated == null ? 1 : 0;
            }

            Assert.InRange(healed, 50, 60);
        }

        [Fact]
        public void LoQueSigue_BajaLaSalud_LoNotaTuGente_YTerminaEnUrgencia()
        {
            World world = Adult(3);
            Character player = world.Player;
            UntreatedRules.Ignore(world, RepoPacks.Content, player, "diagnostico.sifilis");
            int before = player.Stats.Health;
            for (int month = 0; month < 60 && player.Untreated != null && !player.Untreated.Serious; month++)
            {
                new WeekCycle().AdvanceWeeks(world, world.Date.WeeksToNextMonth);
                UntreatedRules.Month(world, RepoPacks.Content, player);
            }

            Assert.NotNull(player.Untreated);
            Assert.True(player.Untreated!.Serious);
            Assert.True(player.Stats.Health < before);
            Assert.Single(world.Journal, e => e.TextKey == UntreatedRules.StillSickJournal);
        }

        [Fact]
        public void IrAlMedico_LePoneNombreConSuPorque_YDejaDeEmpeorar()
        {
            World world = Adult(4);
            world.Player.WeakMonths = 3;
            UntreatedRules.Ignore(world, RepoPacks.Content, world.Player, "diagnostico.lumbago");
            Assert.Empty(world.Player.MedicalRecord);

            UntreatedRules.Treat(world, RepoPacks.Content, world.Player, null, null);

            Assert.Null(world.Player.Untreated);
            MedicalEntry entry = Assert.Single(world.Player.MedicalRecord);
            Assert.Equal("diagnostico.lumbago", entry.DiagnosisId);
            Assert.Contains("causa.salud_baja", entry.Causes);
        }

        [Fact]
        public void UnaMalaSemana_NoEnferma_PeroTresMesesConLaSaludBajaSubenElRiesgo()
        {
            World world = Adult(5);
            double normal = MedicalRecordRules.RiskFactor(world, RepoPacks.Content, world.Player, "diagnostico.influenza");
            world.Player.Stats.Health = 20;
            StatusSystem.TrackWeakness(world.Player);
            Assert.Equal(normal, MedicalRecordRules.RiskFactor(world, RepoPacks.Content, world.Player, "diagnostico.influenza"), 6);
            StatusSystem.TrackWeakness(world.Player);
            StatusSystem.TrackWeakness(world.Player);
            Assert.True(MedicalRecordRules.RiskFactor(world, RepoPacks.Content, world.Player, "diagnostico.influenza") > normal);
            world.Player.Stats.Health = 60;
            StatusSystem.TrackWeakness(world.Player);
            Assert.Equal(0, world.Player.WeakMonths);
        }

        [Theory]
        [InlineData(false, "evento.chile.salud.sigues_mal")]
        [InlineData(true, "evento.chile.salud.urgencia_descuido")]
        public void LoPendiente_TeDetiene_YAlAtenderteSeCierra(bool serious, string eventId)
        {
            var session = new LifeSession(RepoPacks.Content, 8, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            Character player = session.World.Player;
            // La sífilis casi no se pasa sola: así la prueba no depende del azar del mes.
            player.Untreated = new UntreatedIllness("diagnostico.sifilis", session.World.Date) { Months = 1, Serious = serious };
            for (int step = 0; step < 60 && session.Pending?.EventId != eventId; step++)
            {
                if (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[session.Pending.AvailableOptions.Count - 1]);
                }
                else
                {
                    session.Advance(1);
                }
            }

            Assert.Equal(eventId, session.Pending?.EventId);
            session.Choose(session.Pending!.AvailableOptions[0]);
            Assert.Null(player.Untreated);
            Assert.Contains(player.MedicalRecord, e => e.DiagnosisId == "diagnostico.sifilis");
        }

        [Fact]
        public void Enfermo_ElAvisoDiceElSintoma_NoElNombre_YLaSemanaEsEnCama()
        {
            var session = new LifeSession(RepoPacks.Content, 8, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (30 * GameDate.WeeksPerYear) + 2);
            session.World.Player.Untreated = new UntreatedIllness("diagnostico.influenza", session.World.Date) { Months = 1 };
            var life = new LifePresenter(session);

            Assert.Equal("Tos y fiebre que no se pasan.", life.Sick()!.Symptom);
            Assert.DoesNotContain("nfluenza", life.Sick()!.Symptom + life.Sick()!.Text);
            Assert.Equal("Esta semana: en cama", life.Snapshot().DailyPlaceLabel);

            UntreatedRules.Treat(session.World, RepoPacks.Content, session.World.Player, null, null);
            Assert.Null(life.Sick());
            Assert.True(life.LastConsult()!.Today);
        }

        [Fact]
        public void LoQueDejastePasar_SeGuarda()
        {
            var session = new LifeSession(RepoPacks.Content, 6, "pais.chile");
            session.World.Player.WeakMonths = 2;
            session.World.Player.Untreated = new UntreatedIllness("diagnostico.influenza", session.World.Date) { Months = 2, Serious = true };

            Character loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText()).World.Player;

            Assert.Equal(2, loaded.WeakMonths);
            Assert.Equal("diagnostico.influenza", loaded.Untreated!.DiagnosisId);
            Assert.Equal(2, loaded.Untreated.Months);
            Assert.True(loaded.Untreated.Serious);
        }
    }
}
