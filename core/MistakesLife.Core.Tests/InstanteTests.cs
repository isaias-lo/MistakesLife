using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    public class InstanteTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile que ya tiene <paramref name="age"/> años, con celular e Instante.</summary>
        private static LifeSession Session(int age = 20, ulong seed = 5)
        {
            var session = new LifeSession(RepoPacks.Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            Run(session, "jugador.instalar_app('app.instante')");
            return session;
        }

        /// <summary>Corre solo Instante durante <paramref name="weeks"/> semanas.</summary>
        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new InstanteSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character Mother(LifeSession session) => session.World.GetCharacter(Player(session).MotherId!.Value);

        private static Character NewPerson(LifeSession session, string kind, RelationshipBond bond)
        {
            Run(session, $"jugador.conocer('{kind}')");
            return RelationshipRules.WithBond(session.World, Player(session), bond).OrderBy(c => c.Id).Last();
        }

        /// <summary>Le pasa algo que deja una foto, y la sube.</summary>
        private static InstantPost Post(LifeSession session, string journalKey, bool isPublic)
        {
            session.World.WriteJournal(Player(session).Id, journalKey);
            Weeks(session, 1);
            session.PublishInstant(Player(session).Instante!.Offers.Count - 1, 0, isPublic);
            return Player(session).Instante!.Posts.Last();
        }

        [Fact]
        public void AlTitularte_QuedaLaFotoParaSubir_YSiNoLaSubesSeOlvida()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            session.World.WriteJournal(Player(session).Id, "diario.software.titulacion");
            Weeks(session, 1);

            InstantOffer offer = Assert.Single(Player(session).Instante!.Offers);
            Assert.Equal("foto.software.titulo", offer.PhotoId);

            Weeks(session, InstanteSystem.OfferWeeks);
            Assert.Empty(Player(session).Instante!.Offers);
        }

        [Fact]
        public void LoQuePasoAntesDeTenerLaApp_NoDejaFotos()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, 20 * GameDate.WeeksPerYear);
            Run(session, "jugador.dar_celular()");
            session.World.WriteJournal(Player(session).Id, "diario.cumpleanos");
            Run(session, "jugador.instalar_app('app.instante')");
            Weeks(session, 1);

            Assert.Empty(Player(session).Instante!.Offers);
        }

        [Fact]
        public void AntesDeLos13_NoHayCuenta()
        {
            LifeSession session = Session(age: 11);
            session.World.WriteJournal(Player(session).Id, "diario.cumpleanos");
            Weeks(session, 1);

            Assert.Null(Player(session).Instante);
            Assert.Null(new Presentation.LifePresenter(session).Instante());
        }

        [Fact]
        public void FotoSoloParaTuGente_LeGustaATuMama_NoATuColega()
        {
            LifeSession session = Session(30);
            Character colleague = NewPerson(session, "colega", RelationshipBond.Colleague);
            RelationshipRules.Edit(session.World, colleague, Player(session)).Affection = Relationship.Max;
            RelationshipRules.Edit(session.World, Mother(session), Player(session)).Affection = Relationship.Max;
            Weeks(session, 1);

            var posts = new List<InstantPost>();
            for (int i = 0; i < 10; i++)
            {
                posts.Add(Post(session, "diario.cumpleanos", isPublic: false));
                Weeks(session, InstanteSystem.LikeWeeks);
            }

            int fromMother = posts.Count(p => p.Likes.Any(l => l.PersonId == Mother(session).Id));
            Assert.True(fromMother >= 5, $"A su mamá le gustaron {fromMother} de 10.");
            Assert.DoesNotContain(posts.SelectMany(p => p.Likes), l => l.PersonId == colleague.Id);
        }

        [Fact]
        public void FotoParaTodos_TambienLaVeTuColega()
        {
            LifeSession session = Session(30);
            Character colleague = NewPerson(session, "colega", RelationshipBond.Colleague);

            Assert.DoesNotContain(colleague, InstanteSystem.Viewers(session.World, Player(session), isPublic: false));
            Assert.Contains(colleague, InstanteSystem.Viewers(session.World, Player(session), isPublic: true));
            Assert.Contains(Mother(session), InstanteSystem.Viewers(session.World, Player(session), isPublic: false));
        }

        [Fact]
        public void QuienTeTieneRencor_NoTeDaMeGusta()
        {
            LifeSession session = Session(30);
            Relationship feelings = RelationshipRules.Edit(session.World, Mother(session), Player(session));
            feelings.Affection = Relationship.Max;
            feelings.Resentment = InstanteSystem.MaxResentmentToLike;
            Weeks(session, 1);

            for (int i = 0; i < 5; i++)
            {
                InstantPost post = Post(session, "diario.cumpleanos", isPublic: false);
                Weeks(session, InstanteSystem.LikeWeeks);
                Assert.DoesNotContain(post.Likes, l => l.PersonId == Mother(session).Id);
            }
        }

        [Fact]
        public void FotoDeLaFiestaParaTodos_QuedaEnTuHuella_HastaQueLaArchivas()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            Post(session, "diario.universidad.fiesta_mechones", isPublic: false);
            Assert.Empty(InstanteSystem.Footprint(session.Content, Player(session)));

            session.SetInstantPublic(0, true);
            Assert.Single(InstanteSystem.Footprint(session.Content, Player(session)));
            Assert.Single(new Presentation.LifePresenter(session).Instante()!.Footprint);

            session.ArchiveInstant(0);
            Assert.Empty(InstanteSystem.Footprint(session.Content, Player(session)));
        }

        [Fact]
        public void TuHuella_BajaLaProbabilidadDeQueTeLlameUnaEmpresa_ComoEnLaEncuestaDeCareerBuilder()
        {
            LifeSession session = Session(age: 24);
            Weeks(session, 1);
            Post(session, "diario.universidad.fiesta_mechones", isPublic: false);
            Character player = Player(session);
            Run(session, "jugador.marcar('buscando_trabajo')");
            var search = new Economy.JobSearch(Economy.JobSearch.AnyJob) { MethodId = "busqueda.forma.portales" };

            double clean = Economy.JobSearchRules.InterviewChance(session.World, session.Content, player, search);
            session.SetInstantPublic(0, true);
            double withPhoto = Economy.JobSearchRules.InterviewChance(session.World, session.Content, player, search);
            session.ArchiveInstant(0);
            double archived = Economy.JobSearchRules.InterviewChance(session.World, session.Content, player, search);

            Assert.True(clean > 0);
            Assert.Equal(clean * (1 - (0.70 * 0.57)), withPhoto, 6);
            Assert.Equal(clean, archived, 6);
        }

        [Fact]
        public void FotoArchivada_YaNoRecibeMeGusta()
        {
            LifeSession session = Session(30);
            RelationshipRules.Edit(session.World, Mother(session), Player(session)).Affection = Relationship.Max;
            Weeks(session, 1);
            session.World.WriteJournal(Player(session).Id, "diario.cumpleanos");
            Weeks(session, 1);
            session.PublishInstant(0, -1, isPublic: true);
            session.ArchiveInstant(0);
            Weeks(session, InstanteSystem.LikeWeeks);

            Assert.Empty(Player(session).Instante!.Posts[0].Likes);
        }

        [Fact]
        public void Avisos_DicenQuienTeDioMeGustaYQueEsParaTi_YSeVen()
        {
            LifeSession session = Session(30);
            RelationshipRules.Edit(session.World, Mother(session), Player(session)).Affection = Relationship.Max;
            Weeks(session, 1);
            var life = new Presentation.LifePresenter(session);
            for (int i = 0; i < 6 && Player(session).Instante!.TotalLikes == 0; i++)
            {
                Post(session, "diario.cumpleanos", isPublic: false);
                Weeks(session, InstanteSystem.LikeWeeks);
            }

            Presentation.InstanteView view = life.Instante()!;
            Presentation.InstantNoticeView notice = view.Notices.First(n => n.PersonId == Mother(session).Id);
            Assert.True(notice.IsNew);
            Assert.Equal("Mamá", notice.Name);
            Assert.True(view.Unseen > 0);
            Assert.Contains(life.Phone().Apps, a => a.AppId == InstanteSystem.AppId && a.Unread > 0);
            Assert.Contains(view.Posts, p => p.LikedBy.StartsWith("Le gusta a", System.StringComparison.Ordinal));

            life.SeeInstantLikes();
            Assert.Equal(0, life.Instante()!.Unseen);
            Assert.All(life.Instante()!.Notices, n => Assert.False(n.IsNew));
        }

        [Fact]
        public void SubirUnaFoto_ConTextoYParaQuien_YSeGuarda()
        {
            LifeSession session = Session();
            Weeks(session, 1);
            session.World.WriteJournal(Player(session).Id, "diario.pareja.pololeo");
            Weeks(session, 1);
            Presentation.InstantOfferView offer = Assert.Single(new Presentation.LifePresenter(session).Instante()!.Offers);
            Assert.Equal(InstantPhotoDefinition.Captions, offer.Captions.Count);

            session.PublishInstant(offer.Index, 2, isPublic: false);
            Weeks(session, 1);
            session.World.WriteJournal(Player(session).Id, "diario.cumpleanos");
            Weeks(session, 1);

            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());
            InstantAccount account = loaded.World.Player.Instante!;
            InstantPost post = Assert.Single(account.Posts);
            Assert.Equal("foto.pareja", post.PhotoId);
            Assert.Equal(2, post.CaptionIndex);
            Assert.False(post.IsPublic);
            Assert.Equal(Player(session).Instante!.Posts[0].Likes.Count, post.Likes.Count);
            Assert.Equal("foto.cumpleanos", Assert.Single(account.Offers).PhotoId);
            Assert.Equal(Player(session).Instante!.JournalCursor, account.JournalCursor);
        }

        [Fact]
        public void TodaFotoDelPaquete_EscuchaLineasQueAlgoAnotaDeVerdad()
        {
            var used = RepoPacks.Content.UsedTextKeys()
                .Where(k => !k.Value.StartsWith("mensaje ", System.StringComparison.Ordinal)
                    && !k.Value.StartsWith("correo ", System.StringComparison.Ordinal)
                    && !k.Value.StartsWith("foto ", System.StringComparison.Ordinal))
                .Select(k => k.Key)
                .ToHashSet();
            // Lo que anotan los eventos, las acciones y todo lo demás de los paquetes con diario('...').
            var written = System.IO.Directory.GetFiles(RepoPacks.Directory, "*.json", System.IO.SearchOption.AllDirectories)
                .Where(f => !f.Replace('\\', '/').Contains("/lang/"))
                .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(f), @"diario\('([^']+)'\)").Select(m => m.Groups[1].Value))
                .ToHashSet();

            Assert.NotEmpty(RepoPacks.Content.InstantPhotos);
            foreach (InstantPhotoDefinition photo in RepoPacks.Content.InstantPhotos)
            {
                foreach (string key in photo.OnJournal)
                {
                    Assert.True(used.Contains(key) || written.Contains(key), $"{photo.Id}: nadie anota '{key}' en el diario.");
                }
            }
        }

        [Fact]
        public void FotoMalArmada_ElPaqueteNoCarga()
        {
            var content = new ContentDatabase();
            content.AddInstantPhotosJson("prueba", "fotos.json", "[{ \"id\": \"mala\", \"textos\": [\"a\"] }]");
            ContentLoadException ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("'foto.'"));
            Assert.Contains(ex.Errors, e => e.Message.Contains("al_anotar"));
            Assert.Contains(ex.Errors, e => e.Message.Contains("textos"));
        }
    }
}
