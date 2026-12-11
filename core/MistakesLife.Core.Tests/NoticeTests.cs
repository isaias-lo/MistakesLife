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
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// D15-5b, idea 13: los avisos que bajan. Cuando una app del celular tiene algo nuevo, avisa
    /// arriba de la pantalla con su nombre, de quién viene y qué dice; lo que ya estaba sin leer no
    /// vuelve a bajar.
    /// </summary>
    public class NoticeTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Una vida en Chile a los 20 años, con celular, correo y Mensajito.</summary>
        private static LifeSession WithPhone()
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (20 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Run(world, "jugador.dar_celular()");
            Run(world, "jugador.crear_correo()");
            Run(world, "jugador.instalar_app('app.mensajito')");
            world.Player.Chats ??= new ChatInbox(0);
            return session;
        }

        private static void Run(World world, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(world, Content, world.Player, null, readOnly: false));

        [Fact]
        public void LaPrimeraVez_SoloSeAnotaLoQueHay_YNoBajaNada()
        {
            LifeSession session = WithPhone();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");

            Assert.DoesNotContain(new LifePresenter(session).TakeNotices(), n => n.AppId != AppView.BankAppId);
        }

        [Fact]
        public void LlegaUnCorreo_BajaElAvisoDelCorreo_ConQuienLoMandaYElAsunto()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == AppView.MailAppId);
            MailView mail = presenter.Mail(1)[0];

            Assert.Equal(mail.Sender, notice.From);
            Assert.Equal(mail.Subject, notice.Text);
            Assert.Equal(1, notice.Count);
            Assert.False(string.IsNullOrEmpty(notice.AppName));
        }

        [Fact]
        public void UnMensajeDeTuMama_BajaConSuNombre_YAbreSuChat()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            int mother = world.Player.MotherId!.Value;
            world.Player.Chats!.Receive(mother, world.Date, "chat.madre.llegaste", false);

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == ChatSystem.AppId);

            Assert.Equal(mother, notice.Target);
            Assert.Equal(presenter.Chats().Single(c => c.OtherId == mother).Name, notice.From);
        }

        [Fact]
        public void SinNadaNuevo_NoBajaNada_AunqueQuedenCosasSinLeer()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            presenter.TakeNotices();

            Assert.Empty(presenter.TakeNotices());
        }

        [Fact]
        public void VariosCorreosJuntos_UnSoloAviso_QueDiceCuantosMas()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            Run(session.World, "jugador.recibir_correo('correo.servicio.celular_cambio')");

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == AppView.MailAppId);

            Assert.Equal(2, notice.Count);
            Assert.EndsWith("(y 1 más)", notice.Text);
        }
    
        // ─── D15-6e, idea 31: avisos agrupados por app ───

        [Fact]
        public void VariosCorreosJuntos_SeAgrupan_ConCuantosYUnaLineaPorCorreo()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            Run(session.World, "jugador.recibir_correo('correo.servicio.celular_cambio')");

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == AppView.MailAppId);

            Assert.True(notice.IsGroup);
            Assert.Equal("2 correos", notice.CountLabel);
            Assert.Equal(2, notice.Lines.Count);
            Assert.Equal(presenter.Mail(2).Select(m => m.Subject), notice.Lines.Select(l => l.Text));
            Assert.Equal(string.Empty, notice.More);
        }

        [Fact]
        public void EscribenTuMamaYTuPapa_UnSoloAvisoDeMensajito_ConUnaLineaPorPersona_YAbreLaLista()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            int mother = world.Player.MotherId!.Value;
            int father = world.Player.FatherId!.Value;
            world.Player.Chats!.Receive(mother, world.Date, "chat.madre.llegaste", false);
            world.Player.Chats!.Receive(father, world.Date, "chat.padre.partido", false);

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == ChatSystem.AppId);

            Assert.True(notice.IsGroup);
            Assert.Equal("2 mensajes", notice.CountLabel);
            Assert.Equal(-1, notice.Target);
            Assert.Contains(notice.Lines, l => l.From == presenter.Chats().Single(c => c.OtherId == mother).Name);
            Assert.Contains(notice.Lines, l => l.From == presenter.Chats().Single(c => c.OtherId == father).Name);
        }

        [Fact]
        public void ChatsQueYaEstabanSinLeer_NoEntranAlGrupo()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            var presenter = new LifePresenter(session);
            int mother = world.Player.MotherId!.Value;
            int father = world.Player.FatherId!.Value;
            world.Player.Chats!.Receive(father, world.Date, "chat.padre.partido", false);
            presenter.TakeNotices();
            world.Player.Chats!.Receive(mother, world.Date.AddWeeks(1), "chat.madre.llegaste", false);

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == ChatSystem.AppId);

            Assert.False(notice.IsGroup);
            Assert.Equal(mother, notice.Target);
            Assert.Equal(string.Empty, notice.More);
        }

        [Fact]
        public void UnaSolaPersonaConVariosMensajes_NoSeAgrupa_YAbreSuChat()
        {
            LifeSession session = WithPhone();
            World world = session.World;
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            int mother = world.Player.MotherId!.Value;
            world.Player.Chats!.Receive(mother, world.Date, "chat.madre.llegaste", false);
            world.Player.Chats!.Receive(mother, world.Date, "chat.madre.abrigate", false);

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == ChatSystem.AppId);

            Assert.False(notice.IsGroup);
            Assert.Equal(mother, notice.Target);
            Assert.Empty(notice.Lines);
        }

        [Fact]
        public void MasDeTresCorreos_MuestraTres_YElRestoDiceCuantosMas()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            for (int i = 0; i < 5; i++)
            {
                Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");
            }

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == AppView.MailAppId);

            Assert.Equal("5 correos", notice.CountLabel);
            Assert.Equal(LifePresenter.NoticeLines, notice.Lines.Count);
            Assert.Equal("y 2 más", notice.More);
        }

        [Fact]
        public void UnSoloCorreo_NoSeAgrupa()
        {
            LifeSession session = WithPhone();
            var presenter = new LifePresenter(session);
            presenter.TakeNotices();
            Run(session.World, "jugador.recibir_correo('correo.casa.cuentas_vencidas')");

            NoticeView notice = Assert.Single(presenter.TakeNotices(), n => n.AppId == AppView.MailAppId);

            Assert.False(notice.IsGroup);
            Assert.Equal(string.Empty, notice.CountLabel);
            Assert.Equal(string.Empty, notice.More);
        }
    }
}
