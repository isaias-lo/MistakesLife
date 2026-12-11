using System;
using System.Linq;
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
    /// Los remedios con precio (D8-E1c, idea 29 aprobada por Isaias el 06-12-2026): la receta se
    /// saca gratis en el consultorio si lo tienen, o se compra bioequivalente, de marca o en la
    /// farmacia popular, y el gasto queda en Tu dinero.
    /// </summary>
    public class MedicineTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        private static LifePresenter Adult(int age)
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            new WeekCycle().AdvanceWeeks(session.World, (age * GameDate.WeeksPerYear) + 2);
            return new LifePresenter(session);
        }

        private static MedicalEntry Last(World world, string diagnosisId) =>
            world.Player.MedicalRecord.Last(e => e.DiagnosisId == diagnosisId);

        [Fact]
        public void Chile_TieneSusRemediosConPrecio_YElDeMarcaEsElMasCaro()
        {
            foreach (string id in new[] { "remedio.paracetamol", "remedio.ibuprofeno", "remedio.ketoprofeno", "remedio.sertralina", "remedio.zopiclona" })
            {
                MedicineDefinition? medicine = Content.Medicine("pais.chile", id);
                Assert.NotNull(medicine);
                decimal brand = medicine!.Forms.Single(f => f.Id == "forma.marca").Price;
                Assert.All(medicine.Forms.Where(f => f.Id != "forma.marca"), f => Assert.True(f.Price < brand, id));
            }

            Assert.True(Content.CommuneHealth("comuna.puente_alto")!.PopularPharmacy);
        }

        [Fact]
        public void LaConsulta_OfreceDondeSacarElRemedio_ConSuPrecio()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");

            ConsultView consult = presenter.LastConsult()!;

            Assert.NotEmpty(consult.MedicineBox);
            Assert.Contains(consult.MedicineChoices, c => c.FormId == "forma.bioequivalente");
            Assert.Contains(consult.MedicineChoices, c => c.FormId == "forma.marca");
            Assert.Equal(MedicineRules.HasPopularPharmacy(Content, world.Player), consult.MedicineChoices.Any(c => c.FormId == "forma.popular"));
            Assert.All(consult.MedicineChoices, c => Assert.StartsWith("$", c.Price));
            Assert.Empty(consult.MedicineBought);
        }

        [Fact]
        public void ComprarElBioequivalente_LoPaga_QuedaEnTuDinero_YTeDevuelveSalud()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            if (world.Player.Account == null)
            {
                Run(world, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            world.Player.Move(world.Date, "movimiento.prueba", 100000);
            world.Player.Stats.Health = 60;
            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");
            decimal before = world.Player.Money;

            presenter.BuyMedicine("forma.bioequivalente");

            MedicalEntry entry = Last(world, "diagnostico.lumbago");
            Assert.Equal("forma.bioequivalente", entry.MedicineForm);
            Assert.True(entry.MedicinePaid > 0);
            Assert.Equal(before - entry.MedicinePaid, world.Player.Money);
            Assert.Equal(60 + MedicineRules.HealthBack, world.Player.Stats.Health);
            Assert.Contains(world.Player.Account!.Movements, m => m.Id == MedicineRules.BuyMovement && m.Amount == -entry.MedicinePaid);
            ConsultView consult = presenter.LastConsult()!;
            Assert.Empty(consult.MedicineChoices);
            Assert.Contains(presenter.Text("forma.bioequivalente"), consult.MedicineBought);
            Assert.Throws<InvalidOperationException>(() => presenter.BuyMedicine("forma.marca"));
        }

        [Fact]
        public void SinPlata_NoSePuedeComprar_YLaConsultaLoDice()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            world.Player.Move(world.Date, "movimiento.prueba", -world.Player.Money);
            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");

            ConsultView consult = presenter.LastConsult()!;

            Assert.All(consult.MedicineChoices, c => Assert.False(c.CanBuy));
            Assert.All(consult.MedicineChoices, c => Assert.Equal(presenter.Text("ui.remedio.no_alcanza"), c.Note));
            Assert.Throws<InvalidOperationException>(() => presenter.BuyMedicine("forma.bioequivalente"));
        }

        [Fact]
        public void EnElConsultorio_ElParacetamolEsGratis_PeroElKetoprofenoSeCompra()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            decimal before = world.Player.Money;

            Run(world, "jugador.anotar_ficha('diagnostico.resfrio')");
            Run(world, "jugador.retirar_remedio('diagnostico.resfrio')");
            Run(world, "jugador.anotar_ficha('diagnostico.lumbago')");
            Run(world, "jugador.retirar_remedio('diagnostico.lumbago')");

            Assert.Equal(MedicalEntry.FromClinic, Last(world, "diagnostico.resfrio").MedicineForm);
            Assert.Null(Last(world, "diagnostico.lumbago").MedicineForm);
            Assert.Equal(before, world.Player.Money);
        }

        [Fact]
        public void LaCompra_SeGuardaYSeLee()
        {
            LifePresenter presenter = Adult(30);
            World world = presenter.Session.World;
            world.Player.Move(world.Date, "movimiento.prueba", 100000);
            Run(world, "jugador.anotar_ficha('diagnostico.insomnio')");
            presenter.BuyMedicine("forma.marca");

            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());

            MedicalEntry saved = Last(world, "diagnostico.insomnio");
            MedicalEntry read = Last(loaded.World, "diagnostico.insomnio");
            Assert.Equal(saved.MedicineForm, read.MedicineForm);
            Assert.Equal(saved.MedicinePaid, read.MedicinePaid);
        }
    }
}
