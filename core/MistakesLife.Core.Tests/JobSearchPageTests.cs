using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Trabajo cuando no tienes pega y el ícono de cada trabajo (D15-3g, opciones B y B aprobadas
    /// por Isaias el 02-12-2026): tu búsqueda con tus números de verdad, empezar a buscar o cambiar
    /// cómo buscas, y el sello de la foto carnet con el mismo ícono de Vacante y Laburo.
    /// </summary>
    public class JobSearchPageTests
    {
        private static LifeSession Jobless(bool searching)
        {
            LifeSession session = JobCallTests.Searching(degree: false);
            Character player = session.World.Player;
            if (player.Job != null)
            {
                JobCallTests.Run(session, "jugador.dejar_trabajo()");
            }

            if (!searching)
            {
                JobCallTests.Run(session, "jugador.dejar_de_buscar()");
                JobCallTests.Run(session, "jugador.desmarcar('buscando_trabajo')");
            }

            return session;
        }

        [Fact]
        public void SinPega_YBuscando_LaPaginaMuestraTusNumerosDeVerdad()
        {
            LifeSession session = Jobless(searching: true);
            JobCallTests.Run(session, "jugador.buscar_trabajo('busqueda.forma.portales')");
            JobSearch search = session.World.Player.JobSearch!;
            search.Applications = 14;
            search.Weeks = 7;
            search.Interviews = 1;

            JobSearchPageView page = new LifePresenter(session).JobSearchPage()!;

            Assert.True(page.Searching);
            Assert.Equal("7 semanas", page.Weeks);
            Assert.Equal("Postulaciones: 14 · llamadas: 0 · entrevistas: 1", page.Numbers);
            Assert.Equal("Por Portales de empleo", page.Method);
            Assert.Contains(page.Actions, a => a.EventId == "evento.busqueda.cambiar_forma_ahora");
            Assert.DoesNotContain(page.Actions, a => a.EventId == "evento.busqueda.empezar");
        }

        [Fact]
        public void SinPega_YSinBuscar_OfreceEmpezar_YElMomentoTeMarcaComoBuscando()
        {
            LifeSession session = Jobless(searching: false);
            var presenter = new LifePresenter(session);
            JobSearchPageView page = presenter.JobSearchPage()!;

            Assert.False(page.Searching);
            ActionView start = Assert.Single(page.Actions);
            Assert.Equal("Empezar a buscar pega", start.Label);
            Assert.True(session.Request(start.EventId));
            int yes = session.Pending!.AvailableOptions.ToList()
                .FindIndex(i => session.Content.GetEvent(start.EventId).Options[i].TextKey == "opcion.busqueda.empezar.si");
            session.Choose(yes);

            Assert.True(session.World.Player.HasFlag(JobSearchRules.SearchingFlag));
            Assert.True(presenter.JobSearchPage()!.Searching);
        }

        /// <summary>
        /// Una vida con pega y su equipo ya armado. El equipo se arma en la semana siguiente a
        /// entrar, así que se avanza una semana si la vida venía sin pega.
        /// </summary>
        private static LifeSession WorkingWithTeam()
        {
            LifeSession session = WorkTaskTests.WorkingIn("carrera.software.area.desarrollo");
            for (int week = 0; week < 4 && !Work.WorkRules.InTeam(session.World.Player); week++)
            {
                while (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                }

                session.Advance(1);
            }

            return session;
        }

        [Fact]
        public void ConPegaYEquipo_NoHayPaginaDeBusqueda()
        {
            LifeSession session = WorkingWithTeam();
            Assert.True(Work.WorkRules.InTeam(session.World.Player));
            Assert.Null(new LifePresenter(session).JobSearchPage());
        }

        [Fact]
        public void TuPega_LlevaElIconoDeSuArea_YTuEquipoElSelloDeSuTrabajo()
        {
            LifeSession session = WorkingWithTeam();
            var presenter = new LifePresenter(session);
            Character player = session.World.Player;

            PlaceView place = presenter.Place("trabajo")!;
            Assert.NotNull(place.Icon);
            Assert.StartsWith(session.Content.Text(player.Job!.Position!.PositionId, "es"), place.IconLabel);

            // Tu jefa tiene su pega del juego: su sello dice cuál, con su palabra al lado.
            Character boss = Work.WorkRules.Boss(session.World, player)!;
            PersonRowView row = presenter.PersonCard(boss.Id)!.Person;
            Assert.NotNull(row.Icon);
            Assert.False(string.IsNullOrEmpty(row.IconWord));
        }

        [Fact]
        public void QuienBuscaPega_LlevaLaLupaEnElSello()
        {
            LifeSession session = Jobless(searching: true);
            Character player = session.World.Player;
            Character friend = session.World.Characters.First(c => c.IsAlive && c.Id != player.Id && c.AgeInYears(session.World.Date) >= 20);
            friend.Job = null;
            friend.Studies = null;
            friend.WorkStatus = WorkStatus.Unemployed;

            PersonRowView row = new LifePresenter(session).PersonCard(friend.Id)!.Person;

            Assert.Equal(LifePresenter.SearchingIcon, row.Icon);
            Assert.Equal("Busca pega", row.IconWord);
        }
    }
}
