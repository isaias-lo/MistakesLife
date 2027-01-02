using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Las enfermedades comunes, parte 1 (bocetos aprobados por Isaias el 06-12-2026): cada una
    /// tiene causas de tu vida que suben su riesgo, la ficha guarda las que vio la médica, y la
    /// consulta dice el nombre y el porqué.
    /// </summary>
    public class CommonIllnessTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static double Number(World world, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(world, Content, world.Player, null, readOnly: true)).AsNumber(expression);

        private static LifePresenter Adult(int age)
        {
            var session = new LifeSession(Content, 3);
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            return new LifePresenter(session);
        }

        [Fact]
        public void LasDiezEnfermedades_TienenCausasConSusTextos()
        {
            string[] ids =
            {
                "diagnostico.resfrio", "diagnostico.influenza", "diagnostico.gastroenteritis", "diagnostico.lumbago", "diagnostico.tendinitis",
                "diagnostico.estres", "diagnostico.depresion", "diagnostico.insomnio", "diagnostico.hipertension", "diagnostico.diabetes",
            };
            LifePresenter presenter = Adult(30);
            foreach (string id in ids)
            {
                DiagnosisDefinition diagnosis = Content.Diagnosis(id)!;
                Assert.NotEmpty(diagnosis.Causes);
                Assert.All(diagnosis.Causes, c =>
                {
                    Assert.NotEqual(c.Id, presenter.Text(c.Id));
                    if (!c.Protects)
                    {
                        // Lo que protege (D8-4b) solo se nombra cuando lo tienes: no tiene texto ".bien".
                        Assert.NotEqual(c.Id + ".bien", presenter.Text(c.Id + ".bien"));
                    }
                });
            }
        }

        [Fact]
        public void Riesgo_SubeConLasCausasQueTienes()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;

            world.Player.Stats.Energy = 80;
            double rested = Number(world, "jugador.riesgo_enfermedad('diagnostico.insomnio')");
            world.Player.Stats.Energy = 20;
            double tired = Number(world, "jugador.riesgo_enfermedad('diagnostico.insomnio')");

            Assert.Equal(rested * 1.5, tired, 6);
        }

        [Fact]
        public void LaMedica_AnotaLasCausasQueVio_YLaConsultaLasDice()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            world.Player.Stats.Energy = 20;

            Run(world, "jugador.anotar_ficha('diagnostico.insomnio')");

            MedicalEntry entry = Assert.Single(world.Player.MedicalRecord);
            Assert.Contains("causa.sin_energia", entry.Causes);
            ConsultView consult = presenter.LastConsult()!;
            Assert.Equal("Insomnio", consult.Title);
            Assert.True(consult.Causes[0].Active);
            Assert.Equal(presenter.Text("causa.sin_energia"), consult.Causes[0].Text);
            Assert.Contains(consult.Causes, c => !c.Active);
            Assert.Equal(presenter.Text("ui.consulta.consejo"), consult.Advice);
        }

        [Theory]
        [InlineData("atencion.chile.cesfam", true)]
        [InlineData("atencion.chile.consulta_particular", true)]
        [InlineData("atencion.chile.sapu", false)]
        public void LaConsulta_RecuerdaElLugarDondeTeAtendiste_YLaUrgenciaVaSinLugar(string service, bool hasPlace)
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            var moment = new EventScope(world, Content, world.Player, null, readOnly: false);

            Effect.Parse($"jugador.atenderse('{service}')").Apply(moment);
            Effect.Parse("jugador.anotar_ficha('diagnostico.influenza')").Apply(moment);

            string placeId = presenter.LastConsult()!.PlaceId;
            string expected = hasPlace ? Content.HealthPlaces.First(p => p.Service == service).Id : string.Empty;
            Assert.Equal(expected, placeId);
            Assert.Equal(hasPlace, presenter.HealthSection().Places.Any(p => p.Id == placeId));
        }

        [Fact]
        public void LoQueVaYViene_SeAnotaCadaVez_YLaFichaCuentaLasVeces()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;

            Run(world, "jugador.anotar_ficha('diagnostico.resfrio')");
            new WeekCycle().AdvanceWeeks(world, 20);
            Run(world, "jugador.anotar_ficha('diagnostico.resfrio')");

            Assert.Equal(2, world.Player.MedicalRecord.Count(e => e.DiagnosisId == "diagnostico.resfrio"));
            MedicalLineView line = Assert.Single(presenter.MedicalRecord().Diagnoses);
            Assert.StartsWith("2 veces", line.Detail);
            Assert.Empty(presenter.MedicalRecord().Medicines);
        }

        [Fact]
        public void LaConsulta_ConLicencia_DiceElReposoEnSemanas()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            if (world.Player.Job == null)
            {
                Run(world, "jugador.trabajar(800000)");
            }

            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");
            Run(world, "jugador.dar_licencia('diagnostico.lumbago', 10)");

            Assert.Equal(presenter.Text("ui.consulta.reposo", 2), presenter.LastConsult()!.Rest);
        }

        [Fact]
        public void LaConsulta_SeDejaDeVerDespuesDeUnosMeses()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;

            Run(world, "jugador.anotar_ficha('diagnostico.gastroenteritis')");
            Assert.NotNull(presenter.LastConsult());
            new WeekCycle().AdvanceWeeks(world, LifePresenter.ConsultWeeks);

            Assert.Null(presenter.LastConsult());
            Assert.Equal(presenter.Text("ui.ficha.estado.agudo"), Assert.Single(presenter.MedicalRecord().Diagnoses).Mark);
        }

        [Fact]
        public void EnLaPieza_LosPanuelosYElGuatero_SeVenMientrasDuraLaEnfermedad()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            Assert.DoesNotContain("escena.casa.resfriado", presenter.Snapshot().Home.SceneObjects);

            Run(world, "jugador.anotar_ficha('diagnostico.resfrio')");
            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");
            var sick = presenter.Snapshot().Home.SceneObjects;
            new WeekCycle().AdvanceWeeks(world, 4);
            var later = presenter.Snapshot().Home.SceneObjects;

            Assert.Contains("escena.casa.resfriado", sick);
            Assert.Contains("escena.casa.guatero", sick);
            Assert.DoesNotContain("escena.casa.resfriado", later);
            Assert.DoesNotContain("escena.casa.guatero", later);
        }

        [Fact]
        public void LasCausas_SeGuardanYSeLeen()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            world.Player.Stats.Energy = 20;
            Run(world, "jugador.anotar_ficha('diagnostico.insomnio')");

            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());

            Assert.Equal(world.Player.MedicalRecord[0].Causes, loaded.World.Player.MedicalRecord[0].Causes);
        }

        [Fact]
        public void CadaEnfermedadDeChile_EsUnMomentoConSuRiesgo()
        {
            foreach (string id in new[] { "resfrio", "influenza", "gastroenteritis", "lumbago", "tendinitis", "estres", "depresion", "insomnio" })
            {
                EventDefinition? moment = Content.Events.FirstOrDefault(e => e.Id == "evento.chile.enfermedad." + id);
                Assert.NotNull(moment);
                Assert.Contains("diagnostico." + id, moment!.ProbabilityFactor);
            }
        }
    }
}
