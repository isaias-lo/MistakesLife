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
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Vitrina, la tienda de apps del celular (docs/publicacion.md 7.8).</summary>
    public class AppStoreTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        private static Value Eval(LifeSession session, string expression) =>
            Expression.Parse(expression).Evaluate(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: true));

        private static LifeSession SessionAtAge(int years, string country = "pais.chile", int parentResponsibility = 40)
        {
            var session = new LifeSession(RepoPacks.Content, 5, country);
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, years * GameDate.WeeksPerYear + 2);
            // Sin depender de la semilla: la mamá (o el papá) es estricta o no según la prueba.
            Character? parent = AppStoreRules.Guardian(session.World, session.World.Player);
            if (parent != null)
            {
                Personality p = parent.Personality;
                parent.Personality = new Personality(p.Openness, parentResponsibility, p.Extraversion, p.Agreeableness, p.Neuroticism);
            }

            return session;
        }

        private static AppDefinition App(LifeSession session, string id) => session.Content.App(id)!;

        [Fact]
        public void Vitrina_NoMuestraLasAppsDeFabrica()
        {
            var catalog = AppStoreRules.Catalog(RepoPacks.Content).Select(a => a.Id).ToList();

            Assert.DoesNotContain("app.correo", catalog);
            Assert.DoesNotContain("app.llamadas", catalog);
            Assert.Contains("app.instante", catalog);
        }

        [Fact]
        public void Instante_ConDoceAnios_DiceQueFaltaUnAnio_YConTreceSeBajaGratis()
        {
            LifeSession session = SessionAtAge(12);
            Run(session, "jugador.dar_celular()");
            AppDefinition instante = App(session, "app.instante");

            Assert.Equal(AppStoreStatus.TooYoung, AppStoreRules.Status(session.World, session.World.Player, instante));
            Assert.Equal(1, AppStoreRules.YearsLeft(session.World, session.World.Player, instante));

            new WeekCycle().AdvanceWeeks(session.World, GameDate.WeeksPerYear);
            Assert.Equal(AppStoreStatus.Available, AppStoreRules.Status(session.World, session.World.Player, instante));
            AppStoreRules.Download(session.World, session.Content, session.World.Player, "app.instante");
            Assert.True(session.World.Player.Phone!.Has("app.instante"));
        }

        [Fact]
        public void SinCelular_NadaSePuedeBajar()
        {
            LifeSession session = SessionAtAge(20);

            Assert.Equal(AppStoreStatus.NoPhone, AppStoreRules.Status(session.World, session.World.Player, App(session, "app.instante")));
        }

        [Fact]
        public void Mercado_PideCuentaEnElBanco_YNoDejaMentirLaEdad()
        {
            LifeSession adult = SessionAtAge(20);
            Run(adult, "jugador.dar_celular()");
            Assert.Equal(AppStoreStatus.NeedsAccount, AppStoreRules.Status(adult.World, adult.World.Player, App(adult, "app.mercado")));

            LifeSession kid = SessionAtAge(15);
            Run(kid, "jugador.dar_celular()");
            Assert.Equal(AppStoreStatus.TooYoung, AppStoreRules.Status(kid.World, kid.World.Player, App(kid, "app.mercado")));
            Assert.False(Eval(kid, "jugador.puede_mentir_edad('app.mercado')").AsBool("prueba"));
            Assert.True(Eval(kid, "jugador.puede_mentir_edad('app.flechazo')").AsBool("prueba"));
        }

        [Fact]
        public void MentirLaEdad_BajaLaApp_YDejaLaMarca()
        {
            LifeSession session = SessionAtAge(11);
            Run(session, "jugador.dar_celular()");

            Run(session, "jugador.bajar_app_mintiendo('app.instante')");

            Assert.True(session.World.Player.Phone!.Has("app.instante"));
            Assert.True(session.World.Player.HasFlag(AppStoreRules.LiedFlag));
            Assert.True(Eval(session, "jugador.apps_edad_falsa").AsBool("prueba"));
        }

        [Fact]
        public void MentirLaEdad_SinFaltarEdad_DaUnErrorClaro()
        {
            LifeSession session = SessionAtAge(14);
            Run(session, "jugador.dar_celular()");

            var ex = Assert.Throws<ScriptException>(() => Run(session, "jugador.bajar_app_mintiendo('app.instante')"));
            Assert.Contains("puede_mentir_edad", ex.Message);
        }

        [Fact]
        public void MensajitoQueTeInstalanTusPapas_NoCuentaComoEdadFalsa()
        {
            LifeSession session = SessionAtAge(9);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mensajito')");

            Assert.False(Eval(session, "jugador.apps_edad_falsa").AsBool("prueba"));
        }

        [Fact]
        public void BorrarAppsDeEdadFalsa_SoloBorraLasMentidas()
        {
            LifeSession session = SessionAtAge(11);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mensajito')");
            Run(session, "jugador.bajar_app_mintiendo('app.instante')");

            Run(session, "jugador.borrar_apps_edad_falsa()");

            Assert.False(session.World.Player.Phone!.Has("app.instante"));
            Assert.True(session.World.Player.Phone.Has("app.mensajito"));
            Assert.False(Eval(session, "jugador.apps_edad_falsa").AsBool("prueba"));
        }

        [Fact]
        public void AlCumplirLaEdad_LaAppMentidaYaNoCuenta()
        {
            LifeSession session = SessionAtAge(12);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.bajar_app_mintiendo('app.instante')");

            new WeekCycle().AdvanceWeeks(session.World, GameDate.WeeksPerYear);

            Assert.False(Eval(session, "jugador.apps_edad_falsa").AsBool("prueba"));
        }

        [Fact]
        public void LosMomentosDeVitrina_DicenDondePasan()
        {
            var events = RepoPacks.Content.Events.Where(e => e.Id.StartsWith("evento.vitrina.")).ToList();

            Assert.Equal(14, events.Count);
            Assert.All(events, e => Assert.False(string.IsNullOrEmpty(e.Place)));
        }
    
        // ─── Parte 2: la pantalla y "la vida te avisa y tú la bajas" ───

        [Fact]
        public void CelularNuevo_TraeVitrina_YNingunaAppDeTuVidaApareceSola()
        {
            LifeSession session = SessionAtAge(30);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.abrir_cuenta('banco.chile.nacional')");
            var presenter = new LifePresenter(session);

            var apps = presenter.Phone().Apps.Select(a => a.AppId).ToList();
            Assert.Contains(AppStoreRules.AppId, apps);
            Assert.DoesNotContain("app.banco", apps);
            Assert.DoesNotContain("app.mi_techo", apps);
            Assert.DoesNotContain("app.mercado", apps);
            Assert.Equal("Vitrina", presenter.Phone().Apps.Single(a => a.AppId == AppStoreRules.AppId).Name);
        }

        [Fact]
        public void ParaTi_SonLasQueTuVidaTePide_ConSuMotivo_YElGloboLasCuenta()
        {
            LifeSession session = SessionAtAge(30);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.abrir_cuenta('banco.chile.nacional')");
            var presenter = new LifePresenter(session);

            VitrinaView vitrina = presenter.Vitrina()!;
            Assert.Contains(vitrina.ForYou, a => a.AppId == "app.banco" && a.Reason == "Tu banco te pidió bajarla");
            Assert.Contains(vitrina.ForYou, a => a.AppId == "app.mi_techo" && a.Reason == "Ya tienes edad para buscar dónde vivir");
            Assert.Contains(vitrina.ForYou, a => a.AppId == "app.mercado");
            Assert.DoesNotContain(vitrina.ForYou, a => a.AppId == "app.vacante");
            int fromLife = AppStoreRules.Suggestions(session.World, session.Content, session.World.Player).Count(s => s.FromLife);
            Assert.Equal(fromLife, presenter.Phone().Apps.Single(a => a.AppId == AppStoreRules.AppId).Unread);

            presenter.DownloadApp("app.mi_techo");
            Assert.Contains(presenter.Phone().Apps, a => a.AppId == "app.mi_techo");
            Assert.DoesNotContain(presenter.Vitrina()!.ForYou, a => a.AppId == "app.mi_techo");
            Assert.Equal(AppStoreStatus.Installed, presenter.Vitrina()!.All.Single(a => a.AppId == "app.mi_techo").Status);
        }

        [Fact]
        public void BuscandoTrabajo_TeSugiereElPortal()
        {
            LifeSession session = SessionAtAge(25);
            Run(session, "jugador.dar_celular()");
            Assert.DoesNotContain(new LifePresenter(session).Vitrina()!.ForYou, a => a.AppId == "app.vacante");

            session.World.Player.SetFlag("buscando_trabajo");
            Assert.Contains(new LifePresenter(session).Vitrina()!.ForYou, a => a.AppId == "app.vacante" && a.Reason.Contains("buscando trabajo"));
        }

        [Fact]
        public void LaFicha_DiceLoQuePide_ConCheck_YSiPuedesMentir()
        {
            LifeSession session = SessionAtAge(12);
            Run(session, "jugador.dar_celular()");
            VitrinaView vitrina = new LifePresenter(session).Vitrina()!;

            VitrinaAppView instante = vitrina.All.Single(a => a.AppId == "app.instante");
            Assert.False(instante.CanDownload);
            Assert.True(instante.CanLie);
            Assert.Equal("Desde los 13", instante.StatusLabel);
            Assert.Contains(instante.Requirements, r => r.Text == "Tener celular" && r.Met);
            Assert.Contains(instante.Requirements, r => r.Text == "Tener 13 años · tienes 12" && !r.Met);

            VitrinaAppView mercado = vitrina.All.Single(a => a.AppId == "app.mercado");
            Assert.False(mercado.CanLie);
            Assert.Contains(mercado.Requirements, r => r.Text == "Tener cuenta en un banco" && !r.Met);

            // Las que se pueden bajar van primero; las que faltan, al final.
            Assert.Equal(AppStoreStatus.Available, vitrina.All[0].Status);
            Assert.True(vitrina.All.Last().Status == AppStoreStatus.TooYoung || vitrina.All.Last().Status == AppStoreStatus.NeedsAccount);
        }

        [Fact]
        public void LoQueUsaTuGente_SonHasta3Caras_ConEdadParaUsarla()
        {
            LifeSession session = SessionAtAge(16);
            Run(session, "jugador.dar_celular()");
            VitrinaView vitrina = new LifePresenter(session).Vitrina()!;

            foreach (VitrinaAppView app in vitrina.All)
            {
                Assert.True(app.People.Count <= LifePresenter.VitrinaFaces);
                AppDefinition definition = App(session, app.AppId);
                Assert.All(app.People, p => Assert.True(p.AgeInYears >= definition.MinAge));
                if (!definition.Social)
                {
                    Assert.Empty(app.People);
                }
            }

            Assert.NotEmpty(vitrina.All.Single(a => a.AppId == "app.mensajito").People);
        }

        [Fact]
        public void PartidaGuardadaAntes_NoPierdeLasAppsQueVeia()
        {
            LifeSession session = SessionAtAge(30);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.abrir_cuenta('banco.chile.nacional')");
            session.World.Player.SetFlag("buscando_trabajo");
            session.World.Player.Phone!.Uninstall(AppStoreRules.AppId);

            JObject save = JObject.Parse(session.SaveToText());
            save["version"] = 116;
            LifeSession loaded = LifeSession.Load(RepoPacks.Content, save.ToString());

            var apps = loaded.World.Player.Phone!.Apps;
            Assert.Contains(AppStoreRules.AppId, apps);
            Assert.Contains("app.banco", apps);
            Assert.Contains("app.vacante", apps);
            Assert.Contains("app.mi_techo", apps);
            Assert.Contains("app.mercado", apps);
        }

        [Fact]
        public void PartidaGuardadaAntes_DeUnNino_NoRecibeLasAppsDeAdulto()
        {
            LifeSession session = SessionAtAge(14);
            Run(session, "jugador.dar_celular()");

            JObject save = JObject.Parse(session.SaveToText());
            save["version"] = 116;
            var apps = LifeSession.Load(RepoPacks.Content, save.ToString()).World.Player.Phone!.Apps;

            Assert.DoesNotContain("app.mi_techo", apps);
            Assert.DoesNotContain("app.mercado", apps);
            Assert.DoesNotContain("app.banco", apps);
        }

        [Fact]
        public void QuererBajarSinLaEdad_AbreLaCartaConLaApp_YMentirLaBaja()
        {
            LifeSession session = SessionAtAge(12);
            Run(session, "jugador.dar_celular()");
            var presenter = new LifePresenter(session);

            Assert.True(presenter.AskToLieForApp("app.instante"));
            EventView pending = presenter.Snapshot().PendingEvent!;
            Assert.Equal(AppStoreRules.LieEventId, pending.EventId);
            Assert.Contains("Instante", pending.Text);
            Assert.Contains("13 años", pending.Text);
            MomentCardView card = presenter.MomentCard()!;
            Assert.Equal("app.instante", card.AppId);
            MomentChoiceView lie = card.Choices[1];
            Assert.NotEmpty(lie.Gains);
            Assert.Contains(lie.Losses, l => l.Contains("cerrarte la cuenta"));

            session.Choose(1);
            Assert.True(session.World.Player.Phone!.Has("app.instante"));
            Assert.True(session.World.Player.HasFlag(AppStoreRules.LiedAppFlag("app.instante")));
            Assert.Null(AppStoreRules.AskedApp(session.World.Player));
        }

        [Fact]
        public void QuererBajarSinLaEdad_YEsperar_NoLaBaja_NiQuedaPedida()
        {
            LifeSession session = SessionAtAge(12);
            Run(session, "jugador.dar_celular()");
            var presenter = new LifePresenter(session);

            Assert.True(presenter.AskToLieForApp("app.mitubo"));
            session.Choose(0);

            Assert.False(session.World.Player.Phone!.Has("app.mitubo"));
            Assert.Null(AppStoreRules.AskedApp(session.World.Player));
            Assert.Throws<System.InvalidOperationException>(() => presenter.AskToLieForApp("app.mercado"));
        }

        [Fact]
        public void VidasDeDoceAnios_QueQuierenInstante_LlegaLaCarta()
        {
            Assert.Contains(AppStoreRules.LieEventId, CareerAreaLives.VitrinaLieEvents(RepoPacks.Content, lives: 2));
        }

        [Fact]
        public void CadaOpcionConIcono_TieneSuImagen()
        {
            string icons = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RepoPacks.Directory)!,
                "unity", "Assets", "MistakesLife", "Resources", "Iconos");
            foreach (var ev in RepoPacks.Content.Events)
            {
                foreach (var option in ev.Options.Where(o => o.Icon != null))
                {
                    string icon = option.Icon!;
                    var codes = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < icon.Length; i += char.IsSurrogatePair(icon, i) ? 2 : 1)
                    {
                        int code = char.ConvertToUtf32(icon, i);
                        if (code != 0xFE0F)
                        {
                            codes.Add(code.ToString("x"));
                        }
                    }

                    string file = string.Join("-", codes);
                    Assert.True(System.IO.File.Exists(System.IO.Path.Combine(icons, file + ".png")),
                        $"Falta la imagen Resources/Iconos/{file}.png del ícono de {option.TextKey} ({ev.Id}).");
                }
            }
        }
}
}
