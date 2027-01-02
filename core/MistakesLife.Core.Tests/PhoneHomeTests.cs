using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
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
    /// El inicio del celular (apps del celular, PR 1, opción A del 27-12-2026): la foto de tu vida de
    /// fondo, quién te escribió, el último correo y la carta de la primera vez de Vitrina.
    /// </summary>
    public class PhoneHomeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static LifeSession WithPhone()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            world.Player.Phone = null;
            world.Player.Mail = null;
            world.Player.Chats = null;
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.crear_correo()");
            Run(world, "jugador.instalar_app('app.mensajito')");
            world.Player.Chats = new ChatInbox(0);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void SinCelular_NoHayInicio()
        {
            LifeSession session = WithPhone();
            session.World.Player.Phone = null;

            Assert.Null(new LifePresenter(session).PhoneHome());
        }

        [Fact]
        public void SiempreHayFotoDeFondo_YDiceDondeEs()
        {
            PhoneHomeView home = new LifePresenter(WithPhone()).PhoneHome()!;

            Assert.NotNull(home.Wallpaper);
            Assert.False(string.IsNullOrWhiteSpace(home.Where));
            Assert.False(string.IsNullOrWhiteSpace(home.Wallpaper.Key));
            // Siempre un lugar con gente (la casa por fuera con el letrero no sirve de fondo).
            Assert.NotNull(home.Wallpaper.Scene);
        }

        [Fact]
        public void SinNadaNuevo_LosAvisosVanVacios()
        {
            PhoneHomeView home = new LifePresenter(WithPhone()).PhoneHome()!;

            Assert.Null(home.Writer);
            Assert.Empty(home.OtherWriters);
            Assert.Equal(0, home.WaitingChats);
            Assert.Null(home.Mail);
        }

        [Fact]
        public void TeEscriben_ElPrimeroVaGrandeYLosDemasConSuCara()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            int mother = world.Player.MotherId!.Value;
            int father = world.Player.FatherId!.Value;
            world.Player.Chats!.Receive(father, world.Date, "chat.madre.llegaste", false);
            world.Player.Chats!.Receive(mother, world.Date.AddWeeks(1), "chat.madre.llegaste", false);
            var presenter = new LifePresenter(session);

            PhoneHomeView home = presenter.PhoneHome()!;

            Assert.Equal(2, home.WaitingChats);
            Assert.NotNull(home.Writer);
            Assert.Single(home.OtherWriters);
            Assert.NotEqual(home.Writer!.OtherId, home.OtherWriters[0].OtherId);

            presenter.ReadChat(home.Writer.OtherId);
            presenter.ReadChat(home.OtherWriters[0].OtherId);
            Assert.Null(presenter.PhoneHome()!.Writer);
        }

        [Fact]
        public void UnCorreoSinLeer_SaleEnElAviso_HastaQueLoLees()
        {
            LifeSession session = WithPhone();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            var presenter = new LifePresenter(session);

            PhoneHomeView home = presenter.PhoneHome()!;
            Assert.NotNull(home.Mail);
            Assert.Equal(1, home.UnreadMail);

            presenter.ReadMail(home.Mail!.Index);
            Assert.Null(presenter.PhoneHome()!.Mail);
        }

        [Fact]
        public void PrimerCelular_LaCartaDeVitrinaSale_HastaQueLaAbres()
        {
            var presenter = new LifePresenter(WithPhone());

            Assert.True(presenter.PhoneHome()!.WelcomeVitrina);
            Assert.Contains(presenter.Phone().Apps, a => a.AppId == AppStoreRules.AppId && a.IsNew);

            presenter.OpenedApp(AppStoreRules.AppId);
            Assert.False(presenter.PhoneHome()!.WelcomeVitrina);
        }

        [Fact]
        public void Vitrina_CadaAppDeLaTiendaTieneCategoria_YLasPastillasNoSeRepiten()
        {
            VitrinaView vitrina = new LifePresenter(WithPhone()).Vitrina()!;

            Assert.All(vitrina.All, a => Assert.False(string.IsNullOrEmpty(a.Category), a.AppId + " sin categoría"));
            Assert.All(vitrina.All, a => Assert.DoesNotContain("vitrina.categoria.", a.CategoryLabel));
            Assert.Equal(vitrina.Categories.Count, vitrina.Categories.Select(c => c.Id).Distinct().Count());
            Assert.All(vitrina.All, a => Assert.Contains(vitrina.Categories, c => c.Id == a.Category));
        }

        [Fact]
        public void Vitrina_Flechazo_DiceLaEdadQuePideYSuCategoria()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            VitrinaAppView flechazo = presenter.Vitrina()!.All.Single(a => a.AppId == "app.flechazo");

            Assert.Equal(18, flechazo.MinAge);
            Assert.Equal("citas", flechazo.Category);
        }

        [Fact]
        public void Vitrina_LasEstrellasSonElPromedioDeTuGente()
        {
            VitrinaView vitrina = new LifePresenter(WithPhone()).Vitrina()!;

            foreach (VitrinaAppView app in vitrina.All)
            {
                if (app.Reviews.Count == 0)
                {
                    Assert.Equal(0, app.Rating);
                }
                else
                {
                    Assert.InRange(app.Rating, 1, 5);
                    Assert.Equal(app.Reviews.Average(r => r.Stars), app.Rating, 3);
                }
            }
        }
    }
}
