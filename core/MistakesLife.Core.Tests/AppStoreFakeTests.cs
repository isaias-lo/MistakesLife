using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Vitrina parte 3b (ideas aprobadas por Isaias el 12-12-2026): la app falsa casi igual a la de tu
    /// banco (idea 4) y los permisos que pide una app al abrirla por primera vez (idea 5).
    /// </summary>
    public class AppStoreFakeTests
    {
        private const string Fake = "app.banco_falso";

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida de 25 años en Chile con celular, cuenta en el banco y plata, sin la app del banco.</summary>
        private static LifeSession Adult(ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, 25 * GameDate.WeeksPerYear + 2);
            Run(session, "jugador.dar_celular()");
            if (session.World.Player.Account == null)
            {
                Run(session, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            if (session.World.Player.Phone!.Has(AppStoreRules.BankAppId))
            {
                session.World.Player.Phone.Uninstall(AppStoreRules.BankAppId);
            }

            Run(session, "jugador.dinero += 900000");
            return session;
        }

        /// <summary>Hace que la app falsa esté en Vitrina (como si ya hubiera salido este año).</summary>
        private static void ShowFake(LifeSession session) => session.World.Player.SetFlag(AppStoreRules.FakeAskedPrefix + Fake);

        [Theory]
        [InlineData("Banco Nacional", "Banco Nacionai")]
        [InlineData("Tu Banco", "Tu Banc0")]
        [InlineData("BBVA", "BBVA.")]
        public void ElNombreFalso_CambiaUnaLetraQueSeLeeIgual(string real, string fake)
        {
            Assert.Equal(fake, AppStoreRules.FakeName(real));
        }

        [Fact]
        public void LaAppFalsa_NoEstaEnElCatalogo_YSaleAlLadoDeLaDelBanco()
        {
            LifeSession session = Adult();
            Assert.DoesNotContain(AppStoreRules.Catalog(session.Content), a => a.Id == Fake);

            ShowFake(session);
            VitrinaView view = new LifePresenter(session).Vitrina()!;

            int bank = view.All.ToList().FindIndex(a => a.AppId == AppStoreRules.BankAppId);
            VitrinaAppView fake = view.All[bank + 1];
            Assert.Equal(Fake, fake.AppId);
            Assert.True(fake.IsFake);
            Assert.Equal(AppStoreRules.BankAppId, fake.Imitates);
            Assert.Equal(view.All[bank].Brand, fake.Brand);
            Assert.NotEqual(view.All[bank].Name, fake.Name);
            Assert.Single(fake.Requirements);
            Assert.Empty(fake.People);
            Assert.Empty(fake.Reviews);
        }

        [Fact]
        public void LaAppFalsa_NoSale_SinCuentaOConLaAppDeVerdad()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            ShowFake(session);
            Assert.NotNull(AppStoreRules.VisibleFake(session.World, session.Content, player));

            Run(session, "jugador.instalar_app('app.banco')");
            Assert.Null(AppStoreRules.VisibleFake(session.World, session.Content, player));

            var kid = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            kid.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(kid.World, 10 * GameDate.WeeksPerYear);
            Run(kid, "jugador.dar_celular()");
            kid.World.Player.SetFlag(AppStoreRules.FakeAskedPrefix + Fake);
            Assert.Null(kid.World.Player.Account);
            Assert.Null(AppStoreRules.VisibleFake(kid.World, kid.Content, kid.World.Player));
        }

        [Fact]
        public void LaAppFalsa_SaleAlgunosAnios_YElMismoAzarTodoElAnio()
        {
            int years = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                LifeSession session = Adult(seed);
                AppDefinition? first = AppStoreRules.VisibleFake(session.World, session.Content, session.World.Player);
                AppDefinition? again = AppStoreRules.VisibleFake(session.World, session.Content, session.World.Player);
                Assert.Equal(first?.Id, again?.Id);
                years += first != null ? 1 : 0;
            }

            // Probabilidad de cada año 0,12 (estimación): en 40 vidas sale en algunas, no en todas.
            Assert.InRange(years, 1, 15);
        }

        [Fact]
        public void BajarLaFalsa_AbreLaCartaConSuNombreYLogoCasiIgual()
        {
            LifeSession session = Adult();
            ShowFake(session);
            var presenter = new LifePresenter(session);
            string fakeName = presenter.Vitrina()!.All.Single(a => a.AppId == Fake).Name;

            Assert.True(presenter.DownloadFakeApp(Fake));

            EventView pending = presenter.Snapshot().PendingEvent!;
            Assert.Equal(AppStoreRules.FakeEventId, pending.EventId);
            Assert.Contains(fakeName, pending.Text);
            MomentCardView card = presenter.MomentCard()!;
            Assert.Equal(Fake, card.AppId);
            Assert.Equal(AppStoreRules.BankAppId, card.AppImitates);
            Assert.Equal(session.World.Player.Account!.BankId, card.AppBrand);
            Assert.False(card.AllowsRule);
            Assert.False(session.World.Player.Phone!.Has(Fake));
        }

        [Fact]
        public void PonerLaClave_SacanPlata_QuedaLaMarca_YLaSemanaSiguienteLaDenuncia()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            ShowFake(session);
            session.DownloadFakeApp(Fake);
            decimal before = player.Money;
            int journal = session.World.Journal.Count;

            session.Choose(0);

            Assert.True(player.Money < before);
            Assert.True(player.HasFlag(AppStoreRules.FakeVictimFlag));
            Assert.True(player.HasFlag(AppStoreRules.FakeSeenFlag(Fake)));
            Assert.Contains(session.World.Journal.Skip(journal), j => j.TextKey == AppStoreRules.FakeStolenJournal);
            Assert.Contains(session.World.Seeds.OpenFor(player.Id), s => s.TypeId == AppStoreRules.FakeSeedId);
            Assert.Null(AppStoreRules.VisibleFake(session.World, session.Content, player));
            Assert.Null(AppStoreRules.FakeApp(player));
        }

        [Fact]
        public void Revisar_AvisaAlBanco_YBajaLaDeVerdad_SinPerderPlata()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            ShowFake(session);
            session.DownloadFakeApp(Fake);
            decimal before = player.Money;
            int journal = session.World.Journal.Count;

            session.Choose(1);

            Assert.Equal(before, player.Money);
            Assert.True(player.Phone!.Has(AppStoreRules.BankAppId));
            Assert.False(player.HasFlag(AppStoreRules.FakeVictimFlag));
            Assert.Contains(session.World.Journal.Skip(journal), j => j.TextKey == AppStoreRules.FakeWarnedJournal);
            Assert.Null(AppStoreRules.VisibleFake(session.World, session.Content, player));
        }

        [Fact]
        public void Borrarla_NoPasaNada_YNoVuelveASalir()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            ShowFake(session);
            session.DownloadFakeApp(Fake);
            decimal before = player.Money;

            session.Choose(2);

            Assert.Equal(before, player.Money);
            Assert.False(player.Phone!.Has(AppStoreRules.BankAppId));
            Assert.True(player.HasFlag(AppStoreRules.FakeSeenFlag(Fake)));
            Assert.Null(AppStoreRules.VisibleFake(session.World, session.Content, player));
        }

        [Fact]
        public void AbrirInstante_PorPrimeraVez_PidePermisos_YNoVuelveAPedirlos()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            var presenter = new LifePresenter(session);
            Assert.False(presenter.AskAppPermissions("app.instante"));

            Run(session, "jugador.instalar_app('app.instante')");
            Assert.False(presenter.AskAppPermissions("app.mensajito"));
            Assert.True(presenter.AskAppPermissions("app.instante"));
            Assert.Equal(AppStoreRules.PermissionsEventId, presenter.Snapshot().PendingEvent!.EventId);
            Assert.Equal("app.instante", presenter.MomentCard()!.AppId);
            Assert.False(presenter.MomentCard()!.AllowsRule);

            session.Choose(0);

            Assert.True(player.HasFlag(AppStoreRules.LocationFlag));
            Assert.True(player.HasFlag(AppStoreRules.ContactsFlag));
            Assert.False(presenter.AskAppPermissions("app.instante"));
            Assert.NotEmpty(presenter.Vitrina()!.All.Single(a => a.AppId == "app.instante").PermissionsNote);
        }

        [Fact]
        public void SinPermisoDeFotos_InstanteNoOfreceFotos_YCambiarlosVuelveAPreguntar()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            Run(session, "jugador.instalar_app('app.instante')");
            session.AskAppPermissions("app.instante");
            session.Choose(2);
            Assert.True(player.HasFlag(AppStoreRules.NoPhotosFlag("app.instante")));

            var instante = new WeekCycle().Register(new InstanteSystem(session.Content));
            instante.AdvanceWeeks(session.World, 1);
            session.World.WriteJournal(player.Id, "diario.software.titulacion");
            instante.AdvanceWeeks(session.World, 1);
            Assert.Empty(player.Instante!.Offers);

            new LifePresenter(session).ResetAppPermissions("app.instante");
            Assert.False(player.HasFlag(AppStoreRules.NoPhotosFlag("app.instante")));
            Assert.True(session.AskAppPermissions("app.instante"));
        }

        [Fact]
        public void SoloFotos_NoDaUbicacion_YLaCasaSolaEsMenosProbable()
        {
            LifeSession session = Adult();
            Character player = session.World.Player;
            Run(session, "jugador.instalar_app('app.instante')");
            EventDefinition casaSola = session.Content.GetEvent("evento.nace.casa_sola");
            double Factor() => casaSola.CompiledProbabilityFactor!
                .Evaluate(new EventScope(session.World, session.Content, player, null, readOnly: true))
                .AsNumber("prueba");
            Assert.Equal(1, Factor());

            session.AskAppPermissions("app.instante");
            session.Choose(1);

            Assert.False(player.HasFlag(AppStoreRules.LocationFlag));
            Assert.True(Factor() < 1);
        }
    }
}
