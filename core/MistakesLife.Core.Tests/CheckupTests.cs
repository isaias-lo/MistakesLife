using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>El chequeo del año, el tabaco y el cáncer según tu vida (B3, 27-12-2026).</summary>
    public class CheckupTests
    {
        private static LifeSession Adult(int age, string country = "pais.chile")
        {
            var session = new LifeSession(RepoPacks.Content, 11, country);
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            return session;
        }

        [Theory]
        [InlineData("pais.chile", 0.155)]
        [InlineData("pais.argentina", 0.221)]
        public void Cancer_SumadoHastaLos75_DaElDatoOficialDelPais(string country, double official)
        {
            AgeRiskDefinition risk = RepoPacks.Content.Diagnosis("diagnostico.cancer")!.AgeRisk!;
            double free = 1;
            for (int age = 0; age < 75; age++)
            {
                free *= 1 - (risk.YearlyAt(age, country) * risk.AverageCauses);
            }

            Assert.InRange(1 - free, official - 0.01, official + 0.01);
            Assert.Equal(0, risk.YearlyAt(29, country));
            Assert.True(risk.YearlyAt(70, country) > 5 * risk.YearlyAt(40, country));
        }

        [Fact]
        public void Fumar_YUnCancerEnTusPapas_SubenElRiesgo()
        {
            LifeSession session = Adult(45);
            Character player = session.World.Player;
            double Risk() => MedicalRecordRules.RiskFactor(session.World, RepoPacks.Content, player, "diagnostico.cancer");
            Assert.Equal(1, Risk(), 6);
            player.SetFlag("fuma");
            Assert.Equal(1.45, Risk(), 6);
            session.World.GetCharacter(player.MotherId!.Value).SetFlag(CheckupRules.CancerFlag);
            Assert.Equal(1.45 * 1.18, Risk(), 6);
        }

        [Fact]
        public void Chequeo_SePideUnaVezAlAno_YLePoneNombreALoPendiente()
        {
            LifeSession session = Adult(45);
            var presenter = new LifePresenter(session);
            Character player = session.World.Player;
            player.Untreated = new UntreatedIllness("diagnostico.lumbago", session.World.Date) { Months = 1 };
            player.Routine = new Routine("libre");
            player.FreeTime = new FreeTime(FreeTimeRules.MonthKey(session.World.Date)) { Used = 0 };
            ActionView checkup = Assert.Single(presenter.CareActions());
            Assert.False(string.IsNullOrEmpty(checkup.Note));

            Assert.True(session.Request(checkup.EventId));
            session.Choose(0);

            Assert.Equal(session.World.Date, player.LastCheckup);
            Assert.Null(player.Untreated);
            Assert.Contains(player.MedicalRecord, e => e.DiagnosisId == "diagnostico.lumbago");
            Assert.Empty(presenter.CareActions());
            Assert.Equal(session.World.Date, LifeSession.Load(RepoPacks.Content, session.SaveToText()).World.Player.LastCheckup);
        }

        [Fact]
        public void Cancer_SoloSeEncuentraATiempo_ConElChequeoAlDia()
        {
            EventDefinition early = RepoPacks.Content.GetEvent("evento.cancer_a_tiempo");
            EventDefinition late = RepoPacks.Content.GetEvent("evento.diagnostico_cancer");
            LifeSession session = Adult(60);
            Assert.False(Met(session, early));
            Assert.True(Met(session, late));
            CheckupRules.Do(session.World, RepoPacks.Content, session.World.Player);
            Assert.True(Met(session, early));
        }

        private static bool Met(LifeSession session, EventDefinition definition) =>
            Scripting.Expression.Parse(definition.Conditions!).IsTrue(new Events.EventScope(session.World, RepoPacks.Content, session.World.Player, null, readOnly: true));

        [Fact]
        public void Fumar_CuestaPlataCadaMes_YDejarloLoCorta()
        {
            foreach (string country in new[] { "chile", "argentina" })
            {
                LifeSession session = Adult(30, "pais." + country);
                CountryDefinition definition = RepoPacks.Content.GetCountry("pais." + country);
                var smoke = definition.Economy!.Expenses!.Categories.Single(c => c.Id == "gasto." + country + ".cigarros");
                bool Pays() => Scripting.Expression.Parse(smoke.Conditions!).IsTrue(new Events.EventScope(session.World, RepoPacks.Content, session.World.Player, null, readOnly: true));
                Assert.False(Pays());
                session.World.Player.SetFlag("fuma");
                Assert.True(Pays());
                Assert.True(session.Request("evento.tabaco.dejar"));
                session.Choose(0);
                Assert.False(Pays());
            }
        }
    }
}
