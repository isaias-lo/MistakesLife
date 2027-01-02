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
    /// <summary>Mensajito con vida (rediseño de las apps del celular, 27-12-2026).</summary>
    public class MensajitoLifeTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        private static LifeSession Session(int age = 25)
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mensajito')");
            session.World.Player.Chats ??= new ChatInbox(session.World.Journal.Count);
            return session;
        }

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character Mother(LifeSession session) => session.World.GetCharacter(Player(session).MotherId!.Value);

        private static Character NewFriend(LifeSession session)
        {
            Run(session, "jugador.conocer('amistad')");
            return RelationshipRules.WithBond(session.World, Player(session), RelationshipBond.Friend).OrderBy(c => c.Id).Last();
        }

        private static void Receive(LifeSession session, Character from, string chatId, bool expectsReply = true) =>
            Player(session).Chats!.Receive(from.Id, session.World.Date, chatId, expectsReply);

        private static void Weeks(LifeSession session, int weeks) => new WeekCycle().AdvanceWeeks(session.World, weeks);

        [Fact]
        public void TuMama_VaFijadaSinTocarNada_YSePuedeSoltar()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Character friend = NewFriend(session);
            Receive(session, mother, "chat.madre.como_estas");
            Receive(session, friend, "chat.amigo.hace_tiempo");
            var life = new LifePresenter(session);

            Assert.True(life.Chats().Single(c => c.OtherId == mother.Id).Pinned);
            Assert.False(life.Chats().Single(c => c.OtherId == friend.Id).Pinned);

            life.PinChat(mother.Id, false);
            life.PinChat(friend.Id, true);

            Assert.False(life.Chats().Single(c => c.OtherId == mother.Id).Pinned);
            Assert.True(life.Chats().Single(c => c.OtherId == friend.Id).Pinned);
            Assert.True(life.Chat(friend.Id)!.Pinned);
        }

        [Fact]
        public void LoQueFijaste_SeGuardaConLaPartida()
        {
            LifeSession session = Session();
            Character friend = NewFriend(session);
            Receive(session, friend, "chat.amigo.hace_tiempo");
            session.PinChat(friend.Id, true);
            session.PinChat(Mother(session).Id, false);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Assert.True(ChatPins.IsPinned(loaded.World.Player, loaded.World.GetCharacter(friend.Id)));
            Assert.False(ChatPins.IsPinned(loaded.World.Player, loaded.World.GetCharacter(Mother(session).Id)));
        }

        [Fact]
        public void ChatDondeNadieEscribeHaceMasDeUnAnio_VaAArchivados_PeroNoSiHayAlgoSinLeer()
        {
            LifeSession session = Session();
            Character quiet = NewFriend(session);
            Character waiting = NewFriend(session);
            Receive(session, quiet, "chat.amigo.meme", expectsReply: false);
            session.ReadChat(quiet.Id);
            Receive(session, waiting, "chat.amigo.meme", expectsReply: false);
            Weeks(session, LifePresenter.ChatArchiveWeeks + 1);
            var life = new LifePresenter(session);

            Assert.True(life.Chats().Single(c => c.OtherId == quiet.Id).Archived);
            Assert.False(life.Chats().Single(c => c.OtherId == waiting.Id).Archived);
        }

        [Fact]
        public void NotaDeVoz_TraeSuLargoYLoQueDiceEscrito()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Receive(session, mother, "chat.madre.almuerzo_domingo");
            var life = new LifePresenter(session);

            ChatBubbleView voice = life.Chat(mother.Id)!.Messages.Last();
            Assert.True(voice.IsVoice);
            Assert.Equal(session.Text("chat.madre.almuerzo_domingo"), voice.Text);
            Assert.Matches(@"^\d:\d\d$", voice.VoiceLength);
            Assert.Contains(voice.VoiceLength, life.Chats().Single(c => c.OtherId == mother.Id).LastMessage);
        }

        [Fact]
        public void Foto_EsLaEscenaDelLugarConQuienLaManda()
        {
            LifeSession session = Session();
            Character friend = NewFriend(session);
            Receive(session, friend, "chat.amigo.juntarse");
            var life = new LifePresenter(session);

            OutingView? photo = life.Chat(friend.Id)!.Messages.Last().Photo;
            Assert.NotNull(photo);
            Assert.Equal("lugar.barrio.casa_amigos", photo!.PlaceId);
            Assert.Equal(friend.Id, photo.Player.Id);
            Assert.StartsWith(session.Text("ui.mensajito.foto_con").Replace("{0}", string.Empty).Trim(), life.Chats().Single(c => c.OtherId == friend.Id).LastMessage);
        }

        [Fact]
        public void CadaRespuesta_DiceQueCambia_YElDadoEligeUnaDeEllas()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Receive(session, mother, "chat.madre.almuerzo_domingo");
            var life = new LifePresenter(session);

            ChatView chat = life.Chat(mother.Id)!;
            Assert.Equal(chat.Replies.Count, chat.ReplyOptions.Count);
            GroupEffectView up = chat.ReplyOptions[0].Effects.Single();
            Assert.True(up.Up);
            Assert.Equal(session.Text("ui.relacion.madre"), up.Text);
            Assert.Empty(chat.ReplyOptions[1].Effects);
            Assert.InRange(chat.DiceReply, 0, chat.Replies.Count - 1);
        }

        [Fact]
        public void DejarEnVistoTieneConsecuencia_YLaPantallaLoDiceAntes()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Receive(session, mother, "chat.madre.almuerzo_domingo");
            var life = new LifePresenter(session);

            ChatView chat = life.Chat(mother.Id)!;
            Assert.NotEmpty(chat.IgnoreWarning);
            Assert.False(chat.IgnoreEffect!.Up);

            session.ReadChat(mother.Id);
            session.ReplyChat(mother.Id, 1);
            Assert.Empty(life.Chat(mother.Id)!.IgnoreWarning);
        }

        [Fact]
        public void TuMensaje_QuedaVistoLaSemanaSiguiente()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Receive(session, mother, "chat.madre.almuerzo_domingo");
            session.ReadChat(mother.Id);
            session.ReplyChat(mother.Id, 0);
            var life = new LifePresenter(session);
            Assert.False(life.Chat(mother.Id)!.Messages.Last().Seen);

            Weeks(session, 1);

            Assert.True(life.Chat(mother.Id)!.Messages.Last(m => m.FromPlayer).Seen);
        }

        [Fact]
        public void BajoSuNombre_DiceCuandoEstuvo_YNadaSiYaNoEsta()
        {
            LifeSession session = Session();
            Character mother = Mother(session);
            Receive(session, mother, "chat.madre.como_estas");
            var life = new LifePresenter(session);

            ChatView chat = life.Chat(mother.Id)!;
            Assert.False(chat.Typing);
            Assert.Contains(session.Text("ui.hace.esta_semana").ToLowerInvariant(), chat.Status);

            mother.Die(session.World.Date);
            Assert.Empty(life.Chat(mother.Id)!.Status);
            Assert.False(life.Chat(mother.Id)!.Alive);
        }

        [Fact]
        public void ElGrupoDeTuFamilia_VaFijado_ConDosCaras()
        {
            LifeSession session = Session(15);
            var life = new LifePresenter(session);
            Weeks(session, 30);

            ChatSummaryView? group = life.FamilyGroupSummary();
            if (group == null)
            {
                return;
            }

            Assert.True(group.IsGroup);
            Assert.True(group.Pinned);
            Assert.InRange(group.GroupFaces.Count, 1, 2);
        }

        [Fact]
        public void FotoSinLugarOFormatoQueNoExiste_SeDetecta()
        {
            var content = new ContentDatabase();
            content.AddChatsJson("pack.prueba", "chats.json", @"[
              { ""id"": ""chat.a"", ""de"": ""madre"", ""probabilidad"": 0.1, ""formato"": ""foto"" },
              { ""id"": ""chat.b"", ""de"": ""madre"", ""probabilidad"": 0.1, ""formato"": ""video"" },
              { ""id"": ""chat.c"", ""de"": ""madre"", ""probabilidad"": 0.1, ""formato"": ""foto"", ""foto"": ""lugar.barrio.luna"" }
            ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Source.Contains("chat.a") && e.Message.Contains("foto"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("chat.b") && e.Message.Contains("video"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("chat.c") && e.Message.Contains("lugar.barrio.luna"));
        }
    }
}
