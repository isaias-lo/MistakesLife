using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class MiTuboTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile de <paramref name="age"/> años, con celular y MiTubo.</summary>
        private static LifeSession Session(int age = 20, ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mitubo')");
            return session;
        }

        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new MiTuboSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character Mother(LifeSession session) => session.World.GetCharacter(Player(session).MotherId!.Value);

        /// <summary>La mamá abre su canal y sube su primer video.</summary>
        private static string MotherVideo(LifeSession session)
        {
            Character mother = Mother(session);
            MiTuboSystem.Open(session.World, session.Content, mother, new GameRandom(9));
            return MiTuboRules.PersonVideoKey(mother.Id, 0);
        }

        [Fact]
        public void GenteConCanal_SubeVideosYJuntaVistas()
        {
            LifeSession session = Session();
            MotherVideo(session);
            MiTuboChannel channel = Mother(session).MiTuboChannel!;
            Weeks(session, 52);

            Assert.True(channel.Videos.Count > 1);
            Assert.All(channel.Videos.Where(v => session.World.Date.WeeksSince(v.Date) >= MiTuboRules.GrowWeeks), v => Assert.Equal(v.TargetViews, v.Views));
            Assert.Contains(channel.Videos, v => v.Views > 0);
        }

        [Fact]
        public void LaPortada_MuestraElVideoDeTuMama_YVideosDeDesconocidos()
        {
            LifeSession session = Session();
            string key = MotherVideo(session);
            MiTuboView view = new LifePresenter(session).MiTubo()!;

            MiTuboCardView card = Assert.Single(view.Videos, v => v.Key == key);
            Assert.True(card.IsNew);
            Assert.NotNull(card.Figure);
            Assert.Contains(view.Videos, v => v.Key.StartsWith("c:"));
            Assert.Equal(MiTuboRules.FeedShorts, view.Shorts.Count);
            Assert.Equal(1, view.NewVideos);

            session.OpenMiTubo();
            Assert.Equal(0, new LifePresenter(session).MiTubo()!.NewVideos);
        }

        [Fact]
        public void LaPortada_EsIgualCadaVezQueEntras()
        {
            LifeSession session = Session();
            var first = new LifePresenter(session).MiTubo()!.Videos.Select(v => v.Key + v.When + v.Length).ToList();
            var second = new LifePresenter(session).MiTubo()!.Videos.Select(v => v.Key + v.When + v.Length).ToList();
            Assert.Equal(first, second);
        }

        [Fact]
        public void MeGustaYSuscribirse_LeSubenElCarinoATuMama()
        {
            LifeSession session = Session();
            string key = MotherVideo(session);
            Character mother = Mother(session);
            int before = RelationshipRules.Feelings(session.World, mother, Player(session)).Affection;
            int subscribers = mother.MiTuboChannel!.Subscribers;

            session.LikeMiTubo(key);
            session.SubscribeMiTubo(MiTuboRules.PersonChannelKey(mother.Id));

            Assert.Equal(subscribers + 1, mother.MiTuboChannel.Subscribers);
            Assert.True(RelationshipRules.Feelings(session.World, mother, Player(session)).Affection > before);
            MiTuboWatchView watch = new LifePresenter(session).MiTuboWatch(key)!;
            Assert.True(watch.Liked);
            Assert.True(watch.Subscribed);
        }

        [Fact]
        public void ComentarApoyando_SubeCarino_YLaRespuestaQuedaFija()
        {
            LifeSession session = Session();
            string key = MotherVideo(session);
            Character mother = Mother(session);
            int before = RelationshipRules.Feelings(session.World, mother, Player(session)).Affection;

            string reply = session.CommentMiTubo(key, MiTuboRules.ToneSupport);

            Assert.Equal("mitubo.comentar.apoyar.resp", reply);
            Assert.True(RelationshipRules.Feelings(session.World, mother, Player(session)).Affection > before);
            MiTuboWatchView watch = new LifePresenter(session).MiTuboWatch(key)!;
            MiTuboCommentView yours = watch.Comments.First();
            Assert.True(yours.IsYours);
            Assert.False(string.IsNullOrEmpty(yours.Reply));
            Assert.False(watch.CanComment);
            Assert.Throws<System.InvalidOperationException>(() => session.CommentMiTubo(key, MiTuboRules.ToneJoke));
        }

        [Fact]
        public void UnaBroma_ConPocoCarino_CaeMal()
        {
            LifeSession session = Session();
            string key = MotherVideo(session);
            Character mother = Mother(session);
            RelationshipRules.Edit(session.World, mother, Player(session)).Affection = 10;

            Assert.Equal("mitubo.comentar.bromear.resp.mal", session.CommentMiTubo(key, MiTuboRules.ToneJoke));
        }

        [Fact]
        public void Apoyar_SacaPlata_YAlCreadorLeLlegaEl70PorCiento()
        {
            LifeSession session = Session(25);
            string key = MotherVideo(session);
            Character mother = Mother(session);
            Player(session).Move(session.World.Date, "movimiento.prueba", 100000m);
            decimal mine = Player(session).Money;
            decimal hers = mother.Money;
            decimal amount = MiTuboRules.SupportAmounts(session.World, session.Content, Player(session))[0];

            Assert.Equal(MiTuboRules.Refusal.None, session.SupportMiTubo(key, 0));

            Assert.Equal(mine - amount, Player(session).Money);
            Assert.Equal(hers + System.Math.Round(amount * MiTuboRules.CreatorShare, System.MidpointRounding.AwayFromZero), mother.Money);
        }

        [Fact]
        public void Menor_DeTreceAnios_PuedeVerPeroNoComentar()
        {
            LifeSession session = Session(10);
            string key = MiTuboRules.StrangerVideoKey(session.Content.MiTuboChannels.First().Videos[0].Id);

            session.WatchMiTubo(key);
            MiTuboWatchView watch = new LifePresenter(session).MiTuboWatch(key)!;

            Assert.False(watch.CanInteract);
            Assert.NotEmpty(watch.LockReason);
            Assert.Throws<System.InvalidOperationException>(() => session.LikeMiTubo(key));
            Assert.True(Player(session).MiTubo!.WatchMinutes > 0);
        }

        [Fact]
        public void LoQueMiras_HaceQueLaPortadaTeMuestreMasDeEso()
        {
            LifeSession session = Session();
            string category = "mitubo.cat.finanzas";
            for (int i = 0; i < 20; i++)
            {
                session.WatchMiTubo(MiTuboRules.StrangerVideoKey(session.Content.MiTuboChannels.First(c => c.Category == category).Videos[0].Id));
            }

            MiTuboView view = new LifePresenter(session).MiTubo()!;
            Assert.Equal(category, view.Chips[2].Id);
            Assert.Equal(category, view.MostWatched[0].Id);
            Assert.Equal(100, view.MostWatched[0].Percent);
        }

        [Fact]
        public void Compartir_LlegaPorMensajito()
        {
            LifeSession session = Session();
            string key = MiTuboRules.StrangerVideoKey(session.Content.MiTuboChannels.First().Videos[0].Id);
            Run(session, "jugador.instalar_app('app.mensajito')");
            Character to = MiTuboRules.ShareTargets(session.World, Player(session), key).First();

            session.ShareMiTubo(key, to.Id);

            Assert.Contains(Player(session).Chats!.Open(to.Id).Messages, m => m.TextKey == MiTuboRules.ShareMessage);
            Assert.Empty(MiTuboRules.ShareTargets(session.World, Player(session), key));
        }

        [Fact]
        public void Guardar_YCargar_ConservaMiTubo()
        {
            LifeSession session = Session();
            string key = MotherVideo(session);
            session.CommentMiTubo(key, MiTuboRules.ToneAdvice);
            session.LikeMiTubo(key);
            session.WatchMiTubo(key);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Assert.Equal(session.SaveToText(), loaded.SaveToText());
            Assert.True(loaded.World.Player.MiTubo!.Replies.ContainsKey(key));
            Assert.Single(loaded.World.GetCharacter(Mother(session).Id).MiTuboChannel!.Videos);
        }
    }
}
