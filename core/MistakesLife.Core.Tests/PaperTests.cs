using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5c, tu carpeta de papeles (idea 19 aprobada por Isaias el 05-12-2026): los papeles de
    /// verdad que deja la vida, solo cuando hiciste algo que los produce, cada uno con su mes.
    /// </summary>
    public class PaperTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 26 años, con la carpeta ya empezada y vacía.</summary>
        private static LifePresenter Adult()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, (26 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            player.Job = null;
            player.Lease = null;
            player.EducationStageId = null;
            player.Papers.Clear();
            player.PaperTrail = null;
            PaperSystem.Update(world, Content, player);
            return new LifePresenter(session);
        }

        private static void Week(LifePresenter presenter)
        {
            World world = presenter.Session.World;
            new Simulation.WeekCycle().AdvanceWeeks(world, 1, out _);
            PaperSystem.Update(world, Content, world.Player);
        }

        private static Job Employee(World world, string? companyName)
        {
            Company company = world.CreateCompany("pais.chile", "carrera.software", "empresa.mediana", companyName);
            return new Job(JobKind.Employee, 900000m, 1) { CompanyId = company.Id };
        }

        [Fact]
        public void Contrato_AlEntrarAUnaEmpresa_QuedaEnLaCarpetaConSuMes()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.Job = Employee(world, "empresa.garzon.el_rincon_criollo");

            Week(presenter);

            Paper paper = Assert.Single(world.Player.Papers);
            Assert.Equal(PaperRules.Contract, paper.Kind);
            Assert.Equal(world.Date.TotalWeeks, paper.Week);
            PaperView view = presenter.Paper(0);
            Assert.Equal("Contrato de trabajo", view.Title);
            Assert.Equal("El Rincón Criollo", view.Line);
            Assert.Equal("Firmado", view.Stamp);
            Assert.EndsWith("26 años", view.When);
            Assert.Contains(view.Lines, l => l.Label == "Estado" && l.Value == "Vigente");
        }

        [Fact]
        public void AlIrseDeLaEmpresa_LlegaElFiniquitoYElContratoQuedaTerminado()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.Job = Employee(world, "empresa.garzon.el_rincon_criollo");
            Week(presenter);

            world.Player.Job = null;
            Week(presenter);

            Assert.Equal(new[] { PaperRules.Contract, PaperRules.Severance }, world.Player.Papers.Select(p => p.Kind));
            FolderView work = presenter.Folder("trabajo");
            Assert.Equal(new[] { "Finiquito", "Contrato de trabajo" }, work.Papers.Select(p => p.Title));
            Assert.Contains(work.Papers[1].Lines, l => l.Label == "Estado" && l.Value == "Terminado");
            Assert.Equal("2 papeles", work.CountLabel);
        }

        [Fact]
        public void CambiarseDeEmpresa_DejaFiniquitoDeLaVieja_YContratoDeLaNueva()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.Job = Employee(world, "empresa.garzon.el_rincon_criollo");
            Week(presenter);

            world.Player.Job = Employee(world, "empresa.garzon.la_picada_del_puente");
            Week(presenter);

            Assert.Equal(new[] { PaperRules.Contract, PaperRules.Severance, PaperRules.Contract }, world.Player.Papers.Select(p => p.Kind));
            Assert.Equal("El Rincón Criollo", presenter.Paper(1).Line);
            Assert.Equal("La Picada del Puente", presenter.Paper(2).Line);
        }

        [Fact]
        public void TrabajoInformal_NoDejaNingunPapel()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.Job = new Job(JobKind.Informal, 500000m, 1);

            Week(presenter);
            world.Player.Job = null;
            Week(presenter);

            Assert.Empty(world.Player.Papers);
            Assert.Contains("vacía", presenter.Folder(null).Empty);
        }

        [Fact]
        public void TerminarLaMedia_DejaLaLicenciaDeEnsenanzaMedia()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.EducationStageId = "etapa.chile.media";
            Week(presenter);

            world.Player.EducationStageId = null;
            Week(presenter);

            PaperView paper = Assert.Single(presenter.Folder("estudios").Papers);
            Assert.Equal("Licencia de Enseñanza Media", paper.Title);
            Assert.Equal("Aprobada", paper.Stamp);
        }

        [Fact]
        public void UnTituloNuevo_TieneSuMes_YLosDeAntesDeLaCarpetaDicenDeAntes()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            World world = session.World;
            world.Player.AddDegree("carrera.software.nivel.analista_programador");
            PaperSystem.Update(world, Content, world.Player);
            world.Player.AddDegree("carrera.software.nivel.ingenieria_informatica");
            PaperSystem.Update(world, Content, world.Player);
            var presenter = new LifePresenter(session);

            Assert.Equal("Analista programador", presenter.Paper(0).Title);
            Assert.Equal("De antes", presenter.Paper(0).When);
            Assert.Equal("Ingeniero en informática", presenter.Paper(1).Title);
            Assert.Equal(world.Date.TotalWeeks, world.Player.Papers[1].Week);
        }

        [Fact]
        public void LicenciaMedica_LlevaSuFolio_YSuTimbreSigueElTramite()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            var leave = new SickLeave(world.Date, 14, "diagnostico.cancer", 7, false, 10000m, SickLeaveStatus.Pending);
            world.Player.SickLeaves.Add(leave);
            Week(presenter);
            Assert.Equal("En trámite", presenter.Paper(0).Stamp);

            leave.Status = SickLeaveStatus.Rejected;
            Week(presenter);

            PaperView paper = Assert.Single(presenter.Folder("salud").Papers);
            Assert.Equal("Rechazada", paper.Stamp);
            Assert.True(paper.Bad);
            Assert.Contains(paper.Lines, l => l.Label == "Folio" && l.Value == "7");
        }

        [Fact]
        public void LaCarpeta_SobreviveAlGuardarYCargar()
        {
            LifePresenter presenter = Adult();
            World world = presenter.Session.World;
            world.Player.Job = Employee(world, "empresa.garzon.el_rincon_criollo");
            Week(presenter);

            LifeSession loaded = LifeSession.Load(Content, presenter.Session.SaveToText());

            Paper paper = Assert.Single(loaded.World.Player.Papers);
            Assert.Equal(PaperRules.Contract, paper.Kind);
            Assert.True(loaded.World.Player.PaperTrail!.ContractOpen);
            PaperSystem.Update(loaded.World, Content, loaded.World.Player);
            Assert.Single(loaded.World.Player.Papers);
        }

        [Fact]
        public void UnaVidaJugada_EmpiezaSuCarpetaSola()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;

            session.Advance(4);

            Assert.NotNull(session.World.Player.PaperTrail);
        }
    }
}
