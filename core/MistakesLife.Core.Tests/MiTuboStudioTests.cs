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
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>MiTubo parte 2: tu canal y el estudio para grabar (paquete Creador de contenido).</summary>
    public class MiTuboStudioTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile de <paramref name="age"/> años, con celular, MiTubo y (si se pide) el paquete.</summary>
        private static LifeSession Session(int age = 20, bool pack = true, ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.mitubo')");
            var routine = new Routine("libre");
            for (int day = 0; day < Routine.Days; day++)
            {
                routine.Set(day, RoutineBlock.Afternoon, "actividad.leer");
                routine.Set(day, RoutineBlock.Night, "actividad.tele");
            }

            session.World.Player.Routine = routine;
            if (pack)
            {
                session.OwnedPacks.Add(MiTuboStudioRules.CreatorPack);
            }

            return session;
        }

        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new MiTuboSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        /// <summary>Un video largo y solo de cocina (la idea que no pide a nadie).</summary>
        private static MiTuboDraft Draft() => new MiTuboDraft
        {
            CategoryId = "mitubo.cat.cocina",
            IdeaId = "mitubo.idea.cocina.almuerzo_barato",
        };

        /// <summary>Le da tiempo libre de sobra este mes (el tiempo libre se gasta y se vuelve a llenar al otro).</summary>
        private static void FreeMonth(LifeSession session) => Player(session).FreeTime = null;

        private static LifeSession WithChannel(int age = 20)
        {
            LifeSession session = Session(age);
            Assert.Equal(MiTuboStudioRules.Refusal.None, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
            return session;
        }

        [Fact]
        public void SinPaquete_NoSePuedeAbrirCanal()
        {
            LifeSession session = Session(pack: false);

            Assert.Equal(MiTuboStudioRules.Refusal.NoPack, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
            Assert.False(new LifePresenter(session).MiTuboChannel()!.HasPack);
            Assert.Null(MiTuboStudioRules.Studio(Player(session)));
        }

        [Fact]
        public void ConPaquete_AbreElCanal_ConUnNombreQueLlevaTuNombre()
        {
            LifeSession session = Session();
            MiTuboChannelView before = new LifePresenter(session).MiTuboChannel()!;
            Assert.True(before.HasPack);
            Assert.False(before.HasChannel);
            Assert.Contains(before.Names, n => n.Name.Contains(Player(session).FirstName));

            Assert.True(new LifePresenter(session).OpenMiTuboChannel(0));

            MiTuboChannelView after = new LifePresenter(session).MiTuboChannel()!;
            Assert.True(after.HasChannel);
            Assert.Equal(before.Names[0].Name, after.Name);
            Assert.Equal(MiTuboStudioRules.Refusal.HasChannel, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
        }

        [Fact]
        public void Menor_DeTrece_NoPuedeTenerCanal()
        {
            LifeSession session = Session(10);

            Assert.Equal(MiTuboStudioRules.Refusal.NoAccount, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
            Assert.NotEmpty(new LifePresenter(session).MiTuboChannel()!.Blocked);
        }

        [Fact]
        public void Publicar_GastaTiempoLibre_YElVideoJuntaVistasYSuscriptores()
        {
            LifeSession session = WithChannel();
            FreeMonth(session);
            int before = FreeTimeRules.Left(session.World, session.Content, Player(session));

            MiTuboPublishedView published = new LifePresenter(session).PublishMiTubo(Draft());

            Assert.True(published.Done, published.Refusal);
            Assert.Equal(before - 2, FreeTimeRules.Left(session.World, session.Content, Player(session)));
            MiTuboOwnVideo video = MiTuboStudioRules.Studio(Player(session))!.Videos.Single();
            Weeks(session, MiTuboRules.GrowWeeks + 1);
            Assert.Equal(video.TargetViews, video.Views);
            Assert.True(video.WatchMinutes > 0);
        }

        [Fact]
        public void SinTiempoLibre_NoSePuedeGrabar()
        {
            LifeSession session = WithChannel();
            FreeMonth(session);
            int left = FreeTimeRules.Left(session.World, session.Content, Player(session));
            FreeTimeRules.Spend(session.World, Player(session), left, "prueba");

            Assert.Equal(MiTuboStudioRules.Refusal.NoTime, session.PublishMiTubo(Draft()).Refusal);
        }

        [Fact]
        public void LosCortosYLasSeries_SeDescubren()
        {
            LifeSession session = WithChannel();
            MiTuboDraft shortDraft = Draft();
            shortDraft.Form = MiTuboStudioRules.FormShort;
            Assert.Equal(MiTuboStudioRules.Refusal.Locked, MiTuboStudioRules.Check(session.World, session.Content, Player(session), true, shortDraft));

            var found = new System.Collections.Generic.List<string>();
            for (int i = 0; i < MiTuboStudioRules.ShortsAfterVideos; i++)
            {
                FreeMonth(session);
                found.AddRange(session.PublishMiTubo(Draft()).Found);
                Weeks(session, 1);
            }

            Assert.Contains(MiTuboStudioRules.FoundSeries, found);
            Assert.Contains(MiTuboStudioRules.FoundShorts, found);
            FreeMonth(session);
            MiTuboPublishResult result = session.PublishMiTubo(shortDraft);
            Assert.Equal(MiTuboStudioRules.Refusal.None, result.Refusal);
        }

        [Fact]
        public void UnaSerie_SonTresVideos_UnoPorSemana()
        {
            LifeSession session = WithChannel();
            MiTuboStudio studio = MiTuboStudioRules.Studio(Player(session))!;
            studio.Found.Add(MiTuboStudioRules.FoundSeries);
            FreeMonth(session);
            MiTuboDraft draft = Draft();
            draft.Form = MiTuboStudioRules.FormSeries;

            Assert.Equal(MiTuboStudioRules.Refusal.None, session.PublishMiTubo(draft).Refusal);

            Assert.Equal(3, studio.Videos.Count);
            Assert.Equal(1, studio.Videos[1].Date.WeeksSince(studio.Videos[0].Date));
            Assert.Equal(new[] { 1, 2, 3 }, studio.Videos.Select(v => v.Part));
        }

        [Fact]
        public void EsperarAFinDeMes_DejaElVideoProgramado()
        {
            LifeSession session = WithChannel();
            FreeMonth(session);
            MiTuboDraft draft = Draft();
            draft.WaitMonthEnd = true;

            session.PublishMiTubo(draft);

            MiTuboOwnVideo video = MiTuboStudioRules.Studio(Player(session))!.Videos.Single();
            Assert.Equal(session.World.Date.Month, video.Date.Month);
            Assert.Equal(MiTuboStudioRules.MonthEnd(session.World.Date), video.Date);
        }

        [Fact]
        public void UnaIdeaConAlguien_PideQueEsaPersonaQuieraSalir()
        {
            LifeSession session = WithChannel();
            FreeMonth(session);
            foreach (Character relative in session.World.Characters.Where(c => c.IsAlive && c.Id != Player(session).Id && RelationshipRules.IsFamily(session.World, Player(session), c)))
            {
                RelationshipRules.Edit(session.World, relative, Player(session)).Affection = 10;
            }

            Character? family = MiTuboStudioRules.Partner(session.World, Player(session), "familia");
            Assert.NotNull(family);
            var draft = new MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = "mitubo.idea.cocina.receta_abuela" };
            Assert.Equal(MiTuboStudioRules.Refusal.BadChoice, MiTuboStudioRules.Check(session.World, session.Content, Player(session), true, draft));

            draft.WithId = family!.Id;
            Assert.Equal(MiTuboStudioRules.Refusal.NoPermission, MiTuboStudioRules.Check(session.World, session.Content, Player(session), true, draft));

            RelationshipRules.Edit(session.World, family, Player(session)).Affection = 80;
            Assert.Equal(MiTuboStudioRules.Refusal.None, session.PublishMiTubo(draft).Refusal);
            Assert.Equal(82, RelationshipRules.Feelings(session.World, family, Player(session)).Affection);
        }

        [Fact]
        public void AnunciosPrendidos_SoloDesdeLos18()
        {
            LifeSession session = WithChannel(15);
            FreeMonth(session);
            MiTuboDraft draft = Draft();
            draft.Ads = true;

            Assert.Equal(MiTuboStudioRules.Refusal.BadChoice, session.PublishMiTubo(draft).Refusal);
            Assert.False(new LifePresenter(session).MiTuboStudio()!.AdsAllowed);
        }

        [Fact]
        public void Deporte_SeAbre_ConDeporteEnTuHorario()
        {
            LifeSession session = WithChannel();
            MiTuboStudioView studio = new LifePresenter(session).MiTuboStudio()!;
            MiTuboCategoryOptionView sport = studio.Categories.Single(c => c.Id == "mitubo.cat.deporte");
            Assert.False(sport.Open);
            Assert.NotEmpty(sport.LockText);
        }

        [Fact]
        public void ElEstudio_MuestraCartasConTimbres_YTresTitulos()
        {
            LifeSession session = WithChannel();
            MiTuboStudioView studio = new LifePresenter(session).MiTuboStudio("mitubo.cat.cocina", "mitubo.idea.cocina.almuerzo_barato")!;

            Assert.Contains(studio.Ideas, i => i.Id == "mitubo.idea.cocina.almuerzo_barato" && i.Tags.Any(t => t.Kind == "bueno"));
            Assert.Equal(3, studio.Titles.Count);
            Assert.Equal(3, studio.Thumbnails.Count);
            Assert.Contains(studio.Forms, f => f.Id == MiTuboStudioRules.FormLong && f.Open);
            Assert.Contains(studio.Forms, f => f.Id == MiTuboStudioRules.FormShort && !f.Open);
        }

        [Fact]
        public void LaRacha_SubeAlSubirMesesSeguidos()
        {
            LifeSession session = WithChannel();
            MiTuboStudio studio = MiTuboStudioRules.Studio(Player(session))!;
            for (int month = 0; month < 3; month++)
            {
                FreeMonth(session);
                session.PublishMiTubo(Draft());
                int now = session.World.Date.Month;
                while (session.World.Date.Month == now)
                {
                    Weeks(session, 1);
                }
            }

            Assert.Equal(3, studio.Streak);
        }

        [Fact]
        public void Guardar_YCargar_ConservaTuCanal()
        {
            LifeSession session = WithChannel();
            FreeMonth(session);
            session.PublishMiTubo(Draft());
            Weeks(session, 2);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());

            Assert.Equal(session.SaveToText(), loaded.SaveToText());
            Assert.Single(loaded.World.Player.MiTubo!.Studio!.Videos);
        }
    }
}
