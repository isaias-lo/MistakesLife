using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Vitrina parte 3 (ideas aprobadas por Isaias el 12-12-2026): borrar apps (10), control
    /// parental (7) y reseñas de tu gente (2).
    /// </summary>
    public class AppStoreLifeTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        private static LifeSession SessionAtAge(int years, string country = "pais.chile", int parentResponsibility = 40, int parentKindness = -1)
        {
            var session = new LifeSession(RepoPacks.Content, 5, country);
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, years * GameDate.WeeksPerYear + 2);
            Character? parent = AppStoreRules.Guardian(session.World, session.World.Player);
            Assert.NotNull(parent);
            Personality p = parent!.Personality;
            parent.Personality = new Personality(p.Openness, parentResponsibility, p.Extraversion, parentKindness < 0 ? p.Agreeableness : parentKindness, p.Neuroticism);
            Run(session, "jugador.dar_celular()");
            return session;
        }

        private static AppDefinition App(LifeSession session, string id) => session.Content.App(id)!;

        [Fact]
        public void BorrarInstante_DesconectaDaUnTiempoLibreMas_YAlMesLlegaElMomento()
        {
            LifeSession session = SessionAtAge(16);
            Character player = session.World.Player;
            player.Routine ??= new Routine("libre");
            session.DownloadApp("app.instante");
            int before = FreeTimeRules.Breakdown(session.World, session.Content, player).Raw;

            session.UninstallApp("app.instante");

            Assert.False(player.Phone!.Has("app.instante"));
            Assert.True(player.HasFlag(AppStoreRules.DisconnectedFlag));
            Assert.Equal("app.instante", AppStoreRules.DisconnectedApp(player));
            FreeTimeBreakdown after = FreeTimeRules.Breakdown(session.World, session.Content, player);
            Assert.Equal(before + 1, after.Raw);
            Assert.Contains(after.Gives, g => g.Key == "tiempo.sin_redes" && g.Amount == 1);
            Assert.Contains(session.World.Seeds.OpenFor(player.Id), s => s.TypeId == AppStoreRules.MonthWithoutSeedId);
        }

        [Fact]
        public void VolverABajarLaRed_TerminaLaDesconexion()
        {
            LifeSession session = SessionAtAge(16);
            Character player = session.World.Player;
            session.DownloadApp("app.instante");
            session.UninstallApp("app.instante");

            Run(session, "jugador.volver_a_bajar_red()");

            Assert.True(player.Phone!.Has("app.instante"));
            Assert.False(player.HasFlag(AppStoreRules.DisconnectedFlag));
            Assert.Null(AppStoreRules.DisconnectedApp(player));
            Assert.False(player.HasFlag(AppStoreRules.DeletedFlag("app.instante")));
        }

        [Fact]
        public void LasAppsDeFabrica_NoSeBorran_YLasDemasSi()
        {
            LifeSession session = SessionAtAge(20);

            Assert.False(AppStoreRules.CanUninstall(session.Content, session.World.Player, "app.correo"));
            Assert.Throws<System.InvalidOperationException>(() => session.UninstallApp("app.vitrina"));
            session.DownloadApp("app.flechazo");
            Assert.True(AppStoreRules.CanUninstall(session.Content, session.World.Player, "app.flechazo"));
            session.UninstallApp("app.flechazo");
            Assert.False(session.World.Player.HasFlag(AppStoreRules.DisconnectedFlag));
            Assert.True(session.World.Player.HasFlag(AppStoreRules.DeletedFlag("app.flechazo")));
        }

        [Fact]
        public void LaFicha_DeUnaAppQueTienes_DejaBorrarla_YDiceQueCambia()
        {
            LifeSession session = SessionAtAge(16);
            session.DownloadApp("app.mitubo");
            var presenter = new LifePresenter(session);

            VitrinaAppView mitubo = presenter.Vitrina()!.All.Single(a => a.AppId == "app.mitubo");

            Assert.True(mitubo.CanUninstall);
            Assert.Contains("tiempo libre", mitubo.UninstallNote);
        }

        [Fact]
        public void ConMamaEstricta_AntesDeLos14_PidePermiso_YNoPuedeMentir()
        {
            LifeSession session = SessionAtAge(12, parentResponsibility: 80);
            Character player = session.World.Player;

            Assert.NotNull(AppStoreRules.Supervisor(session.World, session.Content, player));
            Assert.False(AppStoreRules.CanLie(session.World, session.Content, player, App(session, "app.instante")));
            Assert.True(AppStoreRules.NeedsPermission(session.World, session.Content, player, App(session, "app.vacante")));
            Assert.Throws<System.InvalidOperationException>(() => session.DownloadApp("app.vacante"));
            VitrinaAppView vacante = new LifePresenter(session).Vitrina()!.All.Single(a => a.AppId == "app.vacante");
            Assert.True(vacante.NeedsPermission);
            Assert.False(vacante.CanDownload);
            Assert.Contains("14", vacante.ParentNote);
        }

        [Fact]
        public void ConMamaRelajada_NoHayControlParental()
        {
            LifeSession session = SessionAtAge(12, parentResponsibility: 30);

            Assert.Null(AppStoreRules.Supervisor(session.World, session.Content, session.World.Player));
            Assert.True(AppStoreRules.CanLie(session.World, session.Content, session.World.Player, App(session, "app.instante")));
        }

        [Fact]
        public void EnChile_A_Los14_YaNoHayControlParental_EnArgentina_A_Los13()
        {
            LifeSession chile = SessionAtAge(14, parentResponsibility: 90);
            LifeSession argentina = SessionAtAge(13, "pais.argentina", parentResponsibility: 90);
            LifeSession chile13 = SessionAtAge(13, parentResponsibility: 90);

            Assert.Null(AppStoreRules.Supervisor(chile.World, chile.Content, chile.World.Player));
            Assert.Null(AppStoreRules.Supervisor(argentina.World, argentina.Content, argentina.World.Player));
            Assert.NotNull(AppStoreRules.Supervisor(chile13.World, chile13.Content, chile13.World.Player));
        }

        [Fact]
        public void PedirPermiso_AbreLaCartaConTuMama_YLaRespuestaQuedaEnElDiario()
        {
            LifeSession session = SessionAtAge(12, parentResponsibility: 80);
            var presenter = new LifePresenter(session);

            Assert.True(presenter.AskParentForApp("app.vacante"));
            EventView pending = presenter.Snapshot().PendingEvent!;
            Assert.Equal(AppStoreRules.PermissionEventId, pending.EventId);
            Assert.Contains("Vacante", pending.Text);
            Assert.Equal("app.vacante", presenter.MomentCard()!.AppId);

            int journal = session.World.Journal.Count;
            session.Choose(1);

            Character player = session.World.Player;
            Assert.Null(AppStoreRules.PermissionApp(player));
            string line = session.World.Journal.Skip(journal).Select(j => j.TextKey).Single(k => k.StartsWith("diario.vitrina.permiso_", System.StringComparison.Ordinal));
            if (line == "diario.vitrina.permiso_si")
            {
                Assert.True(player.Phone!.Has("app.vacante"));
            }
            else
            {
                Assert.False(player.Phone!.Has("app.vacante"));
                Assert.True(AppStoreRules.Refused(session.World, player, "app.vacante"));
                Assert.Throws<System.InvalidOperationException>(() => presenter.AskParentForApp("app.vacante"));
            }
        }

        [Fact]
        public void UnaMamaAmable_DiceQueSiMasVeces_QueUnaPocoAmable()
        {
            int Yes(int kindness)
            {
                int yes = 0;
                for (int week = 0; week < 60; week++)
                {
                    LifeSession session = SessionAtAge(12, parentResponsibility: 80, parentKindness: kindness);
                    new WeekCycle().AdvanceWeeks(session.World, week);
                    AppStoreRules.AskPermission(session.World, session.Content, session.World.Player, "app.vacante");
                    yes += AppStoreRules.ResolvePermission(session.World, session.Content, session.World.Player, 10) ? 1 : 0;
                }

                return yes;
            }

            Assert.True(Yes(95) > Yes(5));
        }

        [Fact]
        public void NoPedirla_NoDejaUnNo()
        {
            LifeSession session = SessionAtAge(12, parentResponsibility: 80);

            Assert.True(session.AskParentForApp("app.vacante"));
            session.Choose(2);

            Assert.False(session.World.Player.Phone!.Has("app.vacante"));
            Assert.False(AppStoreRules.Refused(session.World, session.World.Player, "app.vacante"));
            Assert.Null(AppStoreRules.PermissionApp(session.World.Player));
        }

        [Fact]
        public void LasEstrellas_SalenDeComoEsLaPersona()
        {
            LifeSession session = SessionAtAge(20);
            Character someone = AppStoreRules.Guardian(session.World, session.World.Player)!;
            AppDefinition instante = App(session, "app.instante");

            someone.Personality = new Personality(80, 50, 90, 50, 50);
            int social = AppStoreRules.ReviewStars(session.World, someone, instante);
            someone.Personality = new Personality(20, 50, 10, 50, 50);
            int shy = AppStoreRules.ReviewStars(session.World, someone, instante);

            Assert.True(social > shy);
            Assert.InRange(shy, 1, 5);
            Assert.InRange(social, 1, 5);
        }

        [Fact]
        public void LaFicha_TraeHastaDosResenasDeTuGente_ConSuTexto()
        {
            LifeSession session = SessionAtAge(16);
            var presenter = new LifePresenter(session);

            foreach (VitrinaAppView app in presenter.Vitrina()!.All)
            {
                Assert.InRange(app.Reviews.Count, 0, LifePresenter.VitrinaReviews);
                foreach (VitrinaReviewView review in app.Reviews)
                {
                    Assert.InRange(review.Stars, 1, 5);
                    Assert.DoesNotContain("vitrina.resena", review.Text);
                    Assert.True(review.Person.AgeInYears >= 13);
                }
            }

            Assert.Contains(presenter.Vitrina()!.All, a => a.Reviews.Count > 0);
        }

        [Fact]
        public void CadaAppDeVitrina_TieneSusResenas()
        {
            LifeSession session = SessionAtAge(20);
            var presenter = new LifePresenter(session);
            foreach (AppDefinition app in AppStoreRules.Catalog(session.Content))
            {
                foreach (string level in new[] { "alta", "media", "baja" })
                {
                    string key = "vitrina.resena." + app.Id.Substring(4) + "." + level;
                    Assert.NotEqual(key, presenter.Text(key));
                }
            }
        }
    }
}
