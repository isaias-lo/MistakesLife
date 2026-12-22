using System.Linq;
using MistakesLife.Core.Characters;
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
    /// <summary>MiTubo parte 3: lo que pasa con tus videos después de subirlos (comentarios, avisos, estadísticas).</summary>
    public class MiTuboAfterTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile de 20 años con celular, MiTubo, Mensajito, el paquete y su canal abierto.</summary>
        private static LifeSession WithChannel(ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, 20 * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mitubo')");
            var routine = new Routine("libre");
            for (int day = 0; day < Routine.Days; day++)
            {
                routine.Set(day, RoutineBlock.Afternoon, "actividad.leer");
                routine.Set(day, RoutineBlock.Night, "actividad.tele");
            }

            session.World.Player.Routine = routine;
            session.OwnedPacks.Add(MiTuboStudioRules.CreatorPack);
            Assert.Equal(MiTuboStudioRules.Refusal.None, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
            return session;
        }

        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new MiTuboSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        private static MiTuboStudio Studio(LifeSession session) => MiTuboStudioRules.Studio(Player(session))!;

        /// <summary>Publica un video de cocina (con tiempo libre de sobra) y devuelve su posición.</summary>
        private static int Publish(LifeSession session, bool comments = true)
        {
            Player(session).FreeTime = null;
            MiTuboPublishResult result = session.PublishMiTubo(new MiTuboDraft
            {
                CategoryId = "mitubo.cat.cocina",
                IdeaId = "mitubo.idea.cocina.almuerzo_barato",
                CommentsOpen = comments,
            });
            Assert.Equal(MiTuboStudioRules.Refusal.None, result.Refusal);
            return Studio(session).Videos.Count - 1;
        }

        /// <summary>Toda tu gente te quiere mucho.</summary>
        private static void Loved(LifeSession session)
        {
            foreach (Character person in MiTuboRules.People(session.World, Player(session)))
            {
                RelationshipRules.Edit(session.World, person, Player(session)).Affection = 100;
            }
        }

        [Fact]
        public void TuGenteQueTeQuiere_VeYComentaTusVideos()
        {
            LifeSession session = WithChannel();
            Loved(session);
            for (int i = 0; i < 4; i++)
            {
                Publish(session);
                Weeks(session, 1);
            }

            MiTuboComment comment = Studio(session).Videos.SelectMany(v => v.Thread).First(c => c.Kind == MiTuboAfterRules.KindPeople);
            Assert.NotNull(comment.AuthorId);
            Assert.Contains(Studio(session).Videos.SelectMany(v => v.News), n => n.Kind == MiTuboAfterRules.NewsCommented && n.PersonId == comment.AuthorId);
        }

        [Fact]
        public void ConMilVistas_LleganDesconocidosYLasMetas()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.TargetViews = 5000;

            Weeks(session, MiTuboRules.GrowWeeks + 1);

            Assert.Equal(MiTuboAfterRules.MaxStrangers, video.Thread.Count(c => c.AuthorId == null && c.ChannelId == null));
            Assert.Contains("meta.1000", Studio(session).Found);
            Assert.Contains(video.News, n => n.Kind == MiTuboAfterRules.NewsGoal && n.Number == 1000);
            Assert.DoesNotContain(video.News, n => n.Kind == MiTuboAfterRules.NewsGoal && n.Number == 10_000);
            Assert.True(video.Comments >= video.Thread.Count);
        }

        [Fact]
        public void LaMeta_AvisaSoloLaPrimeraVez()
        {
            LifeSession session = WithChannel();
            int first = Publish(session);
            Studio(session).Videos[first].TargetViews = 500;
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            int second = Publish(session);
            Studio(session).Videos[second].TargetViews = 500;
            Weeks(session, MiTuboRules.GrowWeeks + 1);

            Assert.Contains(Studio(session).Videos[first].News, n => n.Kind == MiTuboAfterRules.NewsGoal && n.Number == 100);
            Assert.DoesNotContain(Studio(session).Videos[second].News, n => n.Kind == MiTuboAfterRules.NewsGoal);
        }

        [Fact]
        public void ComentariosCerrados_NadieComenta()
        {
            LifeSession session = WithChannel();
            Loved(session);
            int index = Publish(session, comments: false);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.TargetViews = 5000;

            Weeks(session, MiTuboRules.GrowWeeks + 1);

            Assert.Empty(video.Thread);
            Assert.Equal(0, video.Comments);
        }

        [Fact]
        public void Bloquear_BorraSusComentarios_YDejaDeComentar()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.TargetViews = 5000;
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            int comment = video.Thread.FindIndex(c => MiTuboAfterRules.CanBlock(c));
            string seed = video.Thread[comment].Seed;

            session.BlockMiTuboComment(index, comment);

            Assert.True(video.Thread[comment].Deleted);
            Assert.Contains(seed, Studio(session).Blocked);
            Assert.All(Studio(session).Videos.SelectMany(v => v.Thread).Where(c => c.Seed == seed), c => Assert.True(c.Deleted));
        }

        [Fact]
        public void ResponderATuGente_LaAcerca_YBorrarSuComentario_LaAleja()
        {
            LifeSession session = WithChannel();
            Loved(session);
            int index = -1;
            for (int i = 0; i < 6 && (index < 0 || Studio(session).Videos[index].Thread.Count(c => c.AuthorId != null) < 1); i++)
            {
                index = Publish(session);
                Weeks(session, 1);
            }

            MiTuboOwnVideo video = Studio(session).Videos[index];
            int comment = video.Thread.FindIndex(c => c.AuthorId != null);
            Character author = session.World.GetCharacter(video.Thread[comment].AuthorId!.Value);
            RelationshipRules.Edit(session.World, author, Player(session)).Affection = 50;

            session.ReplyMiTuboComment(index, comment, MiTuboAfterRules.ToneThanks);
            Assert.Equal(51, RelationshipRules.Feelings(session.World, author, Player(session)).Affection);
            Assert.Empty(MiTuboAfterRules.Tones(video.Thread[comment]));

            session.DeleteMiTuboComment(index, comment);
            Assert.Equal(51 - MiTuboAfterRules.DeletedAffection, RelationshipRules.Feelings(session.World, author, Player(session)).Affection);
        }

        [Fact]
        public void AUnComentarioFeo_SoloSeLeRespondeConCalmaODevolviendo()
        {
            var rude = new MiTuboComment(MiTuboAfterRules.KindRude, "mitubo.comentario.cocina.feo", new GameDate(0)) { Seed = "x" };
            var spam = new MiTuboComment(MiTuboAfterRules.KindSpam, "mitubo.comentario.spam.1", new GameDate(0)) { Seed = "y" };

            Assert.Equal(new[] { MiTuboAfterRules.ToneCalm, MiTuboAfterRules.ToneBack }, MiTuboAfterRules.Tones(rude));
            Assert.Empty(MiTuboAfterRules.Tones(spam));
            Assert.True(MiTuboAfterRules.ToReview(rude));
            Assert.True(MiTuboAfterRules.ToReview(spam));
        }

        [Fact]
        public void Fijar_DejaUnSoloComentarioArriba()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.TargetViews = 5000;
            Weeks(session, MiTuboRules.GrowWeeks + 1);

            session.PinMiTuboComment(index, 0);
            session.PinMiTuboComment(index, 1);

            Assert.Single(video.Thread, c => c.Pinned);
            Assert.True(video.Thread[1].Pinned);
        }

        [Fact]
        public void MandarTuVideo_LlegaPorMensajito_YSiTeQuiereLoVe()
        {
            LifeSession session = WithChannel();
            Run(session, "jugador.instalar_app('app.mensajito')");
            Loved(session);
            int index = Publish(session);
            Character to = MiTuboAfterRules.ShareTargets(session.World, Player(session), index).First();
            RelationshipRules.Edit(session.World, to, Player(session)).Affection = 100;
            MiTuboOwnVideo video = Studio(session).Videos[index];
            int views = video.Views;

            session.ShareOwnMiTubo(index, to.Id);

            Assert.Equal(views + 1, video.Views);
            Assert.Contains(to.Id, video.SharedWith);
            Assert.Contains(Player(session).Chats!.Open(to.Id).Messages, m => m.TextKey == MiTuboAfterRules.ShareOwnChat);
            Assert.DoesNotContain(MiTuboAfterRules.ShareTargets(session.World, Player(session), index), p => p.Id == to.Id);
        }

        [Fact]
        public void CambiarLaMiniatura_SePuedeUnaVez_YCambiaLasVistasQueFaltan()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.TargetViews = 1000;
            int thumbnail = video.Thumbnail == 2 ? 0 : 2;

            session.ChangeMiTuboThumbnail(index, thumbnail, video.BigText);

            Assert.True(video.ThumbnailChanged);
            Assert.NotEqual(1000, video.TargetViews);
            Assert.False(MiTuboAfterRules.CanChangeThumbnail(session.World, video));
        }

        [Fact]
        public void LasEstadisticas_SumanCien_YLaCurvaBaja()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            MiTuboOwnVideo video = Studio(session).Videos[index];

            Assert.Equal(100, MiTuboAfterRules.Sources(session.Content, Studio(session), video).Sum());
            Assert.Equal(100, MiTuboAfterRules.Ages(session.World, Player(session), video).Sum());
            var curve = MiTuboAfterRules.Curve(video);
            Assert.Equal(11, curve.Count);
            Assert.Equal(1, curve[0]);
            Assert.True(curve.Zip(curve.Skip(1), (a, b) => a >= b).All(x => x));
            Assert.InRange(video.ClickRate, 2.0, 10.0);

            MiTuboVideoPageView page = new LifePresenter(session).MiTuboOwnVideo(index)!;
            Assert.Equal(11, page.Stats.Curve.Count);
            Assert.NotEmpty(page.Stats.ClickText);
            Assert.True(page.Stats.EarnedLocked);
        }

        [Fact]
        public void LosAvisosDeTusVideos_SumanAlGlobo_YSeVenAlAbrirlo()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            Studio(session).Videos[index].TargetViews = 500;
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            int unseen = MiTuboAfterRules.Unseen(Player(session));
            Assert.True(unseen > 0);

            new LifePresenter(session).SeeMiTuboOwnVideo(index);

            Assert.Equal(0, MiTuboAfterRules.Unseen(Player(session)));
        }

        [Fact]
        public void LaPaginaDelVideo_TraeCartasParaModerar()
        {
            LifeSession session = WithChannel();
            int index = Publish(session);
            MiTuboOwnVideo video = Studio(session).Videos[index];
            video.Thread.Add(new MiTuboComment(MiTuboAfterRules.KindRude, "mitubo.comentario.cocina.feo", session.World.Date) { Seed = "troll" });

            MiTuboVideoPageView page = new LifePresenter(session).MiTuboOwnVideo(index)!;

            MiTuboOwnCommentView rude = page.CommentList.First();
            Assert.True(rude.ToReview);
            Assert.Equal(1, page.ReviewCount);
            Assert.Contains(rude.Options, o => o.Id == LifePresenter.MiTuboBlock);
            Assert.Single(rude.Options, o => o.Recommended);
            Assert.All(rude.Options, o => Assert.False(string.IsNullOrEmpty(o.Bad)));
            Assert.StartsWith("@", rude.Author);
        }

        [Fact]
        public void Guardar_YCargar_ConservaComentariosYAvisos()
        {
            LifeSession session = WithChannel();
            Loved(session);
            int index = Publish(session);
            Studio(session).Videos[index].TargetViews = 3000;
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            session.PinMiTuboComment(index, 0);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Assert.Equal(session.SaveToText(), loaded.SaveToText());
            Assert.NotEmpty(loaded.World.Player.MiTubo!.Studio!.Videos[index].Thread);
            Assert.NotEmpty(loaded.World.Player.MiTubo!.Studio!.Videos[index].News);
        }
    }
}
