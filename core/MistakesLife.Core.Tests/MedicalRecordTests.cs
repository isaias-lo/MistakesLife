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
    /// La ficha médica (D8-1): los diagnósticos que dice un médico quedan escritos con su fecha y
    /// quién los dijo, los riesgos salen de los hábitos que el jugador eligió, y el correo del
    /// diagnóstico trae la ficha adjunta como estaba ese día.
    /// </summary>
    public class MedicalRecordTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect, Character? person = null) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false, person));

        private static LifePresenter Adult(int age)
        {
            var session = new LifeSession(Content, 3);
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            return new LifePresenter(session);
        }

        private static Character Doctor(World world) =>
            world.Characters.First(c => c.Id != world.PlayerId && c.IsAlive);

        [Fact]
        public void FichaNueva_SinDiagnosticos_LoDiceYNoInventaRemedios()
        {
            LifePresenter presenter = Adult(30);

            MedicalRecordView record = presenter.MedicalRecord();

            Assert.Empty(record.Diagnoses);
            Assert.Empty(record.Medicines);
            Assert.False(string.IsNullOrWhiteSpace(record.EmptyLine));
            Assert.Equal("Ninguna conocida", record.Allergies.Mark);
        }

        [Fact]
        public void Diagnostico_ConMedico_QuedaConFechaQuienLoDijoYSuRemedio()
        {
            LifePresenter presenter = Adult(45);
            World world = presenter.Session.World;
            Character doctor = Doctor(world);

            Run(world, "jugador.anotar_ficha('diagnostico.hipertension')", doctor);

            MedicalEntry entry = Assert.Single(world.Player.MedicalRecord);
            Assert.Equal(world.Date, entry.Date);
            Assert.Equal(doctor.Id, entry.DoctorId);
            MedicalRecordView record = presenter.MedicalRecord();
            MedicalLineView line = Assert.Single(record.Diagnoses);
            Assert.Equal("Hipertensión", line.Title);
            Assert.Equal("En tratamiento", line.Mark);
            Assert.Contains(doctor.FirstName, line.Detail);
            Assert.Equal(MedicalLineView.ToneNeutral, line.Tone);
            Assert.Equal("remedio.losartan", Assert.Single(record.Medicines).Id);
        }

        [Fact]
        public void Diagnostico_SinTratar_SeVeComoMaloYSinRemedio()
        {
            LifePresenter presenter = Adult(45);

            Run(presenter.Session.World, "jugador.anotar_ficha('diagnostico.diabetes', 'sin_tratamiento')");

            MedicalRecordView record = presenter.MedicalRecord();
            MedicalLineView line = Assert.Single(record.Diagnoses);
            Assert.Equal("Sin tratar", line.Mark);
            Assert.Equal(MedicalLineView.ToneBad, line.Tone);
            Assert.Empty(record.Medicines);
        }

        [Fact]
        public void LaFicha_NoRepiteLoMismo_PeroAnotaCuandoCambiaYGuardaLaPrimeraFecha()
        {
            LifePresenter presenter = Adult(45);
            World world = presenter.Session.World;
            Run(world, "jugador.anotar_ficha('diagnostico.hipertension', 'sin_tratamiento')");
            GameDate first = world.Date;
            new WeekCycle().AdvanceWeeks(world, 10);

            Run(world, "jugador.anotar_ficha('diagnostico.hipertension', 'sin_tratamiento')");
            Run(world, "jugador.anotar_ficha('diagnostico.hipertension')");

            Assert.Equal(2, world.Player.MedicalRecord.Count);
            Assert.Equal(first, MedicalRecordRules.Since(world.Player, "diagnostico.hipertension"));
            Assert.Equal("En tratamiento", Assert.Single(presenter.MedicalRecord().Diagnoses).Mark);
        }

        [Fact]
        public void UnaMarcaDeAntesDeLaFicha_SeMuestraIgual_SinFecha()
        {
            LifePresenter presenter = Adult(50);
            presenter.Session.World.Player.SetFlag("tuvo_cancer");

            MedicalLineView line = Assert.Single(presenter.MedicalRecord().Diagnoses);

            Assert.Equal("diagnostico.cancer", line.Id);
            Assert.Equal("Antes de tu ficha", line.Detail);
        }

        [Fact]
        public void LosRiesgos_SalenDeLaCompraYDeCuantoSeMueve()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            Run(world, "jugador.elegir_compra('compra.con_antojos')");
            Run(world, "jugador.contratar('servicio.transporte.bus')");

            MedicalLineView food = presenter.MedicalRecord().Risks.Single(r => r.Id == "riesgo.alimentacion");
            MedicalLineView moving = presenter.MedicalRecord().Risks.Single(r => r.Id == "riesgo.actividad_fisica");
            Assert.Equal(MedicalLineView.ToneBad, food.Tone);
            Assert.StartsWith("▲", food.Mark);
            Assert.Equal(MedicalLineView.ToneBad, moving.Tone);

            Run(world, "jugador.elegir_compra('compra.basica')");
            Run(world, "jugador.contratar('servicio.transporte.caminando')");

            Assert.All(presenter.MedicalRecord().Risks, r => Assert.Equal(MedicalLineView.ToneGood, r.Tone));
            Assert.All(presenter.MedicalRecord().Risks, r => Assert.StartsWith("▼", r.Mark));
        }

        [Fact]
        public void ElCorreoDelDiagnostico_TraeLaFichaComoEstabaEseDia()
        {
            LifePresenter presenter = Adult(50);
            World world = presenter.Session.World;
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.crear_correo()");
            Run(world, "jugador.anotar_ficha('diagnostico.hipertension')");
            Run(world, "jugador.recibir_correo('correo.salud.diagnostico')");
            new WeekCycle().AdvanceWeeks(world, 20);
            Run(world, "jugador.anotar_ficha('diagnostico.diabetes')");

            MailView mail = presenter.Mail().Single(m => m.MailId == "correo.salud.diagnostico");
            MedicalRecordView? document = presenter.MailRecord(mail.Index);

            Assert.Equal("Ficha médica", mail.Attachment);
            Assert.NotNull(document);
            Assert.Equal("diagnostico.hipertension", Assert.Single(document!.Diagnoses).Id);
            Assert.Empty(document.Risks);
            Assert.Equal(2, presenter.MedicalRecord().Diagnoses.Count);
        }

        [Fact]
        public void UnCorreoSinAdjunto_NoTraeFicha()
        {
            LifePresenter presenter = Adult(20);
            World world = presenter.Session.World;
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.crear_correo()");
            Run(world, "jugador.recibir_correo('correo.bienvenida')");

            MailView mail = presenter.Mail().Single(m => m.MailId == "correo.bienvenida");

            Assert.Equal(string.Empty, mail.Attachment);
            Assert.Null(presenter.MailRecord(mail.Index));
        }

        [Fact]
        public void Guardar_LaFichaMedica_LaCargaIgual()
        {
            LifePresenter presenter = Adult(45);
            World world = presenter.Session.World;
            Character doctor = Doctor(world);
            Run(world, "jugador.anotar_ficha('diagnostico.hipertension', 'sin_tratamiento')", doctor);

            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());

            MedicalEntry entry = Assert.Single(loaded.World.Player.MedicalRecord);
            Assert.Equal("diagnostico.hipertension", entry.DiagnosisId);
            Assert.Equal(MedicalEntry.Untreated, entry.State);
            Assert.Equal(world.Date, entry.Date);
            Assert.Equal(doctor.Id, entry.DoctorId);
        }

        [Fact]
        public void UnPaquete_ConDiagnosticoOAdjuntoQueNoExiste_NoCarga()
        {
            var content = new ContentDatabase();
            content.AddHealthJson("pack.prueba", "salud/ficha.json", @"{
              ""diagnosticos"": [ { ""id"": ""enfermedad.gripe"", ""marca"": ""gripe"" } ],
              ""riesgos"": [ { ""id"": ""riesgo.sueno"", ""alto"": ""jugador.salud <"" } ]
            }");
            content.AddMailJson("pack.prueba", "mail/salud.json", @"[ { ""id"": ""correo.x"", ""remitente"": ""remitente.x"", ""tema"": ""salud"", ""adjunto"": ""documento.carnet"" } ]");
            content.AddEventsJson("pack.prueba", "events/x.json", @"[ { ""id"": ""evento.x"", ""probabilidad_anual"": 0.1, ""efectos"": [""jugador.anotar_ficha('diagnostico.gripe')""] } ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Source.Contains("enfermedad.gripe"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("riesgo.sueno"));
            Assert.Contains(ex.Errors, e => e.Message.Contains("documento.carnet"));
            Assert.Contains(ex.Errors, e => e.Message.Contains("diagnostico.gripe"));
        }
    }
}
