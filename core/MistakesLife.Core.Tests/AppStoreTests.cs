using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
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

        private static LifeSession SessionAtAge(int years)
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, years * GameDate.WeeksPerYear + 2);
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

            Assert.Equal(7, events.Count);
            Assert.All(events, e => Assert.False(string.IsNullOrEmpty(e.Place)));
        }
    }
}
