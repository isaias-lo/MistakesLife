using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// El logo de tu app en Tu vida (idea 14 de los logos, aprobada por Isaias el 07-12-2026): lo que pasó
    /// en una app lleva su sello en la línea de tu vida y en los capítulos.
    /// </summary>
    public class LifeAppMarkTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession At24()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (24 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dejar_trabajo()");
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void LoQuePasaEnUnaApp_LlevaSuSello_YLoDemasNo()
        {
            var presenter = new LifePresenter(At24());

            Assert.Equal("app.flechazo", presenter.AppMark("diario.flechazo.primera_cita")!.AppId);
            Assert.Equal("app.mercado", presenter.AppMark("diario.bolsa.orden_cumplida")!.AppId);
            // Llegar a gerente general es tu pega, no la app.
            Assert.Null(presenter.AppMark("diario.bolsa.gerencia.nombrado"));
            Assert.Null(presenter.AppMark("diario.nacimiento"));
        }

        [Fact]
        public void LoQuePasaEnElBanco_LlevaElSelloDeTuBanco()
        {
            LifeSession session = At24();
            session.World.Player.Money = 100000;
            Run(session.World, "jugador.abrir_cuenta('banco.chile.tapp')");

            AppMarkView mark = new LifePresenter(session).AppMark("diario.chile.banco.cuenta_abierta")!;

            Assert.Equal(AppView.BankAppId, mark.AppId);
            Assert.Equal("banco.chile.tapp", mark.Brand);
        }

        [Fact]
        public void ElCapitulo_LlevaLosSellosDeLasAppsDeCadaMes_SinRepetir()
        {
            LifeSession session = At24();
            World world = session.World;
            world.WriteJournal(world.PlayerId, "diario.bolsa.orden_cumplida");
            world.WriteJournal(world.PlayerId, "diario.bolsa.dividendo");

            ChapterView chapter = new LifePresenter(session).Chapter(world.Date.Year);
            ChapterMonthView month = chapter.Months.Last();

            Assert.Single(month.Apps, m => m.AppId == "app.mercado");
        }
    }
}
