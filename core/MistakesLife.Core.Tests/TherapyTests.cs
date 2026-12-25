using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La terapia con psicóloga (D8-4a, bocetos aprobados por Isaias el 21-12-2026): tu médica te deriva,
    /// tú eliges la forma (GES, bono o particular), cada mes vas y pagas, y la terapia avanza hasta el alta.
    /// Si la dejas a medias, la depresión puede volver (idea 75). Nada empieza solo.
    /// </summary>
    public class TherapyTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static LifeSession Adult(int age)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            return session;
        }

        private static World Referred()
        {
            World world = Adult(30).World;
            Run(world, "jugador.anotar_ficha('diagnostico.depresion')");
            Run(world, "jugador.marcar('terapia.derivado')");
            return world;
        }

        private static void GiveMoney(World world, decimal amount) => world.Player.Move(world.Date, "movimiento.prueba", amount);

        [Fact]
        public void Chile_TieneTresFormas_YElGesEsElMasBarato()
        {
            TherapyRulesDefinition rules = Content.TherapyRules("pais.chile")!;
            Assert.Equal(new[] { "terapia.ges", "terapia.bono", "terapia.particular" }, rules.Forms.Select(f => f.Id));
            Assert.Contains("diagnostico.depresion", rules.Diagnoses);
            World world = Referred();
            decimal ges = TherapyRules.MonthCost(world, world.Player, rules.Forms[0]);
            Assert.All(rules.Forms.Skip(1), f => Assert.True(TherapyRules.MonthCost(world, world.Player, f) > ges));
        }

        [Fact]
        public void SinDerivacion_NoSeEmpieza_NadaPasaSolo()
        {
            World world = Adult(30).World;

            Assert.False(TherapyRules.CanStart(world, Content, world.Player, "terapia.ges"));
            Run(world, "jugador.empezar_terapia('terapia.ges')");
            Assert.Null(TherapyRules.Current(world.Player));
        }

        [Fact]
        public void Derivado_EligeLaForma_YLaPsicologaEsUnaPersona()
        {
            World world = Referred();

            Run(world, "jugador.empezar_terapia('terapia.ges')");

            Therapy therapy = TherapyRules.Current(world.Player)!;
            Assert.Equal("terapia.ges", therapy.FormId);
            Assert.Equal("diagnostico.depresion", therapy.DiagnosisId);
            Character therapist = world.GetCharacter(therapy.TherapistId);
            Assert.True(therapist.IsAlive);
            Assert.True(therapist.AgeInYears(world.Date) >= 27);
            Assert.False(world.Player.HasFlag(TherapyRules.ReferredFlag));
            Assert.Contains(world.Journal, e => e.CharacterId == world.PlayerId && e.TextKey == TherapyRules.StartJournal);
            Assert.Same(therapist, TherapyRules.TherapistFor(world, Content, world.Player, "terapia.ges"));
        }

        [Fact]
        public void CadaMes_PagaYVaASusSesiones_YAvanza()
        {
            World world = Referred();
            GiveMoney(world, 500000);
            Run(world, "jugador.empezar_terapia('terapia.particular')");
            Therapy therapy = TherapyRules.Current(world.Player)!;
            decimal before = world.Player.Money;

            TherapyRules.Month(world, Content, world.Player);

            Assert.Equal(4, therapy.Sessions);
            Assert.True(therapy.Progress >= 4);
            TherapyFormDefinition particular = Content.TherapyRules("pais.chile")!.Forms.Single(f => f.Id == "terapia.particular");
            Assert.Equal(before - TherapyRules.MonthCost(world, world.Player, particular), world.Player.Money);
        }

        [Fact]
        public void SinPlata_NoVa_YQuedaEnElDiario()
        {
            World world = Referred();
            Run(world, "jugador.empezar_terapia('terapia.particular')");
            world.Player.Move(world.Date, "movimiento.prueba", -world.Player.Money);

            TherapyRules.Month(world, Content, world.Player);

            Therapy therapy = TherapyRules.Current(world.Player)!;
            Assert.Equal(0, therapy.Sessions);
            Assert.Contains(world.Journal, e => e.TextKey == TherapyRules.NoMoneyJournal);
        }

        [Fact]
        public void ContarleAAlguien_HaceAvanzarMasCadaSesion()
        {
            World world = Referred();
            Run(world, "jugador.empezar_terapia('terapia.ges')");
            Therapy therapy = TherapyRules.Current(world.Player)!;
            TherapyRulesDefinition rules = Content.TherapyRules("pais.chile")!;
            int alone = TherapyRules.PerSession(world, Content, world.Player, therapy, rules);

            Run(world, "jugador.marcar('terapia.conto')");

            Assert.Equal(alone + rules.Support, TherapyRules.PerSession(world, Content, world.Player, therapy, rules));
        }

        [Fact]
        public void Con100_EsElAlta_YSubeLaFelicidad()
        {
            World world = Referred();
            Run(world, "jugador.empezar_terapia('terapia.ges')");
            Therapy therapy = TherapyRules.Current(world.Player)!;
            world.Player.Stats.Happiness = 40;

            Run(world, "jugador.avanzar_terapia(100)");

            Assert.False(therapy.Active);
            Assert.Equal(Therapy.Discharged, therapy.EndReason);
            Assert.True(world.Player.HasFlag(TherapyRules.DoneFlag));
            Assert.Equal(40 + TherapyRules.DoneHappiness, world.Player.Stats.Happiness);
            Assert.Contains(world.Journal, e => e.TextKey == TherapyRules.DoneJournal);
        }

        [Fact]
        public void DejarlaAMedias_SubeElRiesgoDeQueVuelvaLaDepresion()
        {
            World world = Referred();
            Run(world, "jugador.empezar_terapia('terapia.ges')");
            double before = MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.depresion");

            Run(world, "jugador.dejar_terapia()");

            Assert.Null(TherapyRules.Current(world.Player));
            Assert.Equal(Therapy.Quit, world.Player.Therapies.Last().EndReason);
            Assert.True(MedicalRecordRules.RiskFactor(world, Content, world.Player, "diagnostico.depresion") > before);
            Assert.Contains(world.Journal, e => e.TextKey == TherapyRules.QuitJournal);
        }

        [Fact]
        public void LaPsicologa_EsElConDeSusMomentos_YTeEscribe()
        {
            World world = Referred();
            Run(world, "jugador.empezar_terapia('terapia.ges')");

            Character? therapist = TherapyRules.Therapist(world, world.Player);

            Assert.NotNull(therapist);
            Assert.Equal(TherapyRules.Current(world.Player)!.TherapistId, therapist!.Id);
            Assert.Contains(Content.ChatsForJournal(TherapyRules.StartJournal), c => c.From == TherapyRules.Sender);
        }

        [Fact]
        public void LaTerapia_SeGuardaYSeCarga()
        {
            LifeSession session = Adult(30);
            World world = session.World;
            Run(world, "jugador.anotar_ficha('diagnostico.depresion')");
            Run(world, "jugador.marcar('terapia.derivado')");
            Run(world, "jugador.empezar_terapia('terapia.ges')");
            Run(world, "jugador.avanzar_terapia(30)");

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());

            Therapy therapy = TherapyRules.Current(loaded.World.Player)!;
            Assert.Equal("terapia.ges", therapy.FormId);
            Assert.Equal(30, therapy.Progress);
            Assert.Equal(TherapyRules.Current(world.Player)!.TherapistId, therapy.TherapistId);
        }

        [Fact]
        public void LaDepresionEnLaConsulta_DerivaAPsicologa()
        {
            EventDefinition depression = Content.Events.Single(e => e.Id == "evento.chile.enfermedad.depresion");

            Assert.All(depression.Options.Where(o => o.Effects.Any(e => e.Contains("anotar_ficha('diagnostico.depresion')"))),
                o => Assert.Contains("jugador.marcar('terapia.derivado')", o.Effects));
        }
    }
}
