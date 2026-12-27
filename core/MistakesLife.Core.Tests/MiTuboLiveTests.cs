using System;
using System.Collections.Generic;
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
    /// <summary>MiTubo parte 4: el directo (prepararlo, vivirlo por ratos, resolver lo que pasa y su resumen).</summary>
    public class MiTuboLiveTests
    {
        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>Una vida en Chile (20 años si no se dice otra edad) con celular, MiTubo, Mensajito, el paquete y su canal abierto.</summary>
        private static LifeSession WithChannel(ulong seed = 5, int age = 20)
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
            session.OwnedPacks.Add(MiTuboStudioRules.CreatorPack);
            Assert.Equal(MiTuboStudioRules.Refusal.None, session.OpenMiTuboChannel("mitubo.nombre_canal.propio"));
            return session;
        }

        private static void Weeks(LifeSession session, int weeks) =>
            new WeekCycle().Register(new MiTuboSystem(session.Content)).AdvanceWeeks(session.World, weeks);

        private static Character Player(LifeSession session) => session.World.Player;

        private static MiTuboStudio Studio(LifeSession session) => MiTuboStudioRules.Studio(Player(session))!;

        private static MiTuboLive Live(LifeSession session) => MiTuboLiveRules.Live(Player(session))!;

        private static MiTuboLiveRules.Refusal Start(LifeSession session, string goal = MiTuboLiveRules.GoalSubscribers, int? moderator = null)
        {
            Player(session).FreeTime = null;
            return session.StartMiTuboLive(new MiTuboLiveDraft { CategoryId = "mitubo.cat.cocina", Goal = goal, ModeratorId = moderator });
        }

        private static void Loved(LifeSession session)
        {
            foreach (Character person in MiTuboRules.People(session.World, Player(session)))
            {
                RelationshipRules.Edit(session.World, person, Player(session)).Affection = 80;
            }
        }

        /// <summary>El canal cumple los cuatro requisitos reales para recibir aportes.</summary>
        private static void CanReceive(LifeSession session, int subscribers = 800)
        {
            MiTuboStudio studio = Studio(session);
            for (int i = 0; i < MiTuboLiveRules.SupportUploads; i++)
            {
                Player(session).FreeTime = null;
                Assert.Equal(MiTuboStudioRules.Refusal.None, session.PublishMiTubo(new MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = "mitubo.idea.cocina.almuerzo_barato" }).Refusal);
            }

            studio.Subscribers = subscribers;
            studio.MonthMinutes[FreeTimeRules.MonthKey(session.World.Date)] = MiTuboLiveRules.SupportHours * 60;
        }

        /// <summary>Vive el directo entero, resolviendo lo que pase con la primera respuesta.</summary>
        private static List<string> Watch(LifeSession session)
        {
            var asked = new List<string>();
            for (int i = 0; i < 40 && !Live(session).Finished; i++)
            {
                if (Live(session).Ask.Length > 0)
                {
                    asked.Add(Live(session).Ask);
                    session.AnswerMiTuboLive(MiTuboLiveRules.Answers(Live(session))[0]);
                }

                session.NextMiTuboLive();
            }

            Assert.True(Live(session).Finished);
            return asked;
        }

        /// <summary>Avanza hasta que haya algo que resolver, en la primera vida donde pase.</summary>
        private static LifeSession Asking(string ask, bool moderator = false)
        {
            for (ulong seed = 1; seed < 30; seed++)
            {
                LifeSession session = WithChannel(seed);
                Loved(session);
                Studio(session).Subscribers = 600;
                int? helper = moderator ? MiTuboLiveRules.Moderators(session.World, Player(session))[0].Id : (int?)null;
                Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session, moderator: helper));
                while (!Live(session).Finished)
                {
                    if (Live(session).Ask == ask)
                    {
                        return session;
                    }

                    if (Live(session).Ask.Length > 0)
                    {
                        session.AnswerMiTuboLive(MiTuboLiveRules.Answers(Live(session)).Last());
                    }

                    session.NextMiTuboLive();
                }
            }

            throw new InvalidOperationException("En 30 vidas no pasó: " + ask);
        }

        [Fact]
        public void Empezar_GastaDosTiemposLibres_YTuGenteQueTeQuiereEntra()
        {
            LifeSession session = WithChannel();
            Loved(session);
            Player(session).FreeTime = null;
            int before = FreeTimeRules.Left(session.World, session.Content, Player(session));

            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));

            Assert.Equal(before - MiTuboLiveRules.Afternoons, FreeTimeRules.Left(session.World, session.Content, Player(session)));
            Assert.NotEmpty(Live(session).Present);
            Assert.Equal(MiTuboLiveRules.Refusal.Busy, Start(session));
        }

        [Fact]
        public void ConMenosDe16_SoloConUnAdultoDeTuFamilia()
        {
            LifeSession session = WithChannel(age: 14);
            foreach (Character person in session.World.Characters.Where(c => c.Id != Player(session).Id))
            {
                RelationshipRules.Edit(session.World, person, Player(session)).Affection = 0;
            }

            Assert.Equal(MiTuboLiveRules.Refusal.NeedsAdult, Start(session));
            Loved(session);
            Assert.True(MiTuboLiveRules.Adult(session.World, Player(session))!.AgeInYears(session.World.Date) >= 18);
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
        }

        [Fact]
        public void MetaDePlata_CerradaHastaCumplirLosCuatroRequisitos()
        {
            LifeSession session = WithChannel();
            Assert.Equal(MiTuboLiveRules.Refusal.GoalLocked, Start(session, MiTuboLiveRules.GoalMicrophone));
            CanReceive(session);
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session, MiTuboLiveRules.GoalMicrophone));
            Assert.True(Live(session).GoalAmount > 0);
        }

        [Fact]
        public void Aportes_TeLlegaElSetentaPorCiento()
        {
            LifeSession session = WithChannel();
            CanReceive(session);
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session, MiTuboLiveRules.GoalMicrophone));
            decimal before = Player(session).Money;
            Watch(session);

            MiTuboLive live = Live(session);
            Assert.True(live.Raised > 0);
            Assert.Equal(Math.Round(live.Raised * 0.7m, MidpointRounding.AwayFromZero), live.Paid);
            Assert.Equal(before + live.Paid, Player(session).Money);
            Assert.Equal(live.Lines.Where(l => l.Kind == MiTuboLiveRules.LineSupport).Sum(l => l.Amount), live.Raised);
        }

        [Fact]
        public void SinRequisitos_NoLleganAportes()
        {
            LifeSession session = WithChannel();
            Studio(session).Subscribers = 300;
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
            Watch(session);
            Assert.DoesNotContain(Live(session).Lines, l => l.Kind == MiTuboLiveRules.LineSupport);
            Assert.Equal(0, Live(session).Raised);
        }

        [Fact]
        public void ElChat_NoRepiteLineasYLaMismaVidaSaleIgual()
        {
            var chats = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                LifeSession session = WithChannel();
                Loved(session);
                Studio(session).Subscribers = 400;
                Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
                Watch(session);
                List<string> texts = Live(session).Lines.Select(l => l.TextKey).ToList();
                Assert.Equal(texts.Count, texts.Distinct().Count());
                chats.Add(string.Join("|", texts) + Live(session).Peak);
            }

            Assert.Equal(chats[0], chats[1]);
        }

        [Fact]
        public void MasSuscriptores_MasGenteMirando()
        {
            int Peak(int subscribers)
            {
                LifeSession session = WithChannel();
                Studio(session).Subscribers = subscribers;
                Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
                Watch(session);
                return Live(session).Peak;
            }

            Assert.True(Peak(5000) > Peak(500));
            Assert.True(Peak(500) > Peak(0));
        }

        [Fact]
        public void AlguienPesado_DetieneElChatHastaQueLoResuelves()
        {
            LifeSession session = Asking(MiTuboLiveRules.AskTroll, moderator: true);
            int step = Live(session).Step;
            session.NextMiTuboLive();
            Assert.Equal(step, Live(session).Step);

            Character helper = session.World.GetCharacter(Live(session).ModeratorId!.Value);
            int before = RelationshipRules.Feelings(session.World, helper, Player(session)).Affection;
            session.AnswerMiTuboLive("moderador");
            Assert.Equal(before + 1, RelationshipRules.Feelings(session.World, helper, Player(session)).Affection);
            session.NextMiTuboLive();
            Assert.True(Live(session).Step > step || Live(session).Finished);
        }

        [Fact]
        public void SinModerador_NadieLoSacaPorTi()
        {
            LifeSession session = Asking(MiTuboLiveRules.AskTroll);
            Assert.DoesNotContain("moderador", MiTuboLiveRules.Answers(Live(session)));
            Assert.Throws<InvalidOperationException>(() => session.AnswerMiTuboLive("moderador"));
            session.AnswerMiTuboLive("sacar");
            Assert.NotEmpty(Studio(session).Blocked);
        }

        [Fact]
        public void MostrarTuCalle_AtraeGenteYQuedaMarcado()
        {
            LifeSession session = Asking(MiTuboLiveRules.AskStreet);
            int before = Live(session).Viewers;
            session.AnswerMiTuboLive("mostrar");
            Assert.True(Live(session).Viewers >= before);
            Assert.True(Studio(session).ShowedStreet);
        }

        [Fact]
        public void Encuesta_LaIdeaQueGanaQuedaPedidaHastaQueLaGrabas()
        {
            LifeSession session = WithChannel();
            Loved(session);
            Studio(session).Subscribers = 400;
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
            session.NextMiTuboLive();
            session.ActMiTuboLive(MiTuboLiveRules.ActionPoll);
            string asked = Studio(session).Asked!;
            Assert.Contains(asked, Live(session).Poll);
            Assert.False(MiTuboLiveRules.CanAct(session.World, session.Content, Player(session), MiTuboLiveRules.ActionPoll));

            session.FinishMiTuboLive();
            session.CloseMiTuboLive(save: false);
            Character? with = MiTuboStudioRules.Ideas(session.World, session.Content, Player(session), "mitubo.cat.cocina").First(i => i.Idea.Id == asked).With;
            Player(session).FreeTime = null;
            Assert.Equal(MiTuboStudioRules.Refusal.None, session.PublishMiTubo(new MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = asked, WithId = with?.Id }).Refusal);
            Assert.Null(Studio(session).Asked);
        }

        [Fact]
        public void GuardarComoVideo_QuedaEnTuCanalYJuntaVistas()
        {
            LifeSession session = WithChannel();
            Loved(session);
            Studio(session).Subscribers = 400;
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
            Watch(session);
            session.CloseMiTuboLive(save: true);

            Assert.Null(Studio(session).Live);
            MiTuboOwnVideo video = Assert.Single(Studio(session).Videos);
            Assert.Equal(MiTuboLiveRules.FormLive, video.Form);
            Assert.Equal(1, Studio(session).Streak);
            Weeks(session, 3);
            Assert.True(video.Views > 0);
            Assert.Equal("Cocinando en vivo: pregunten lo que quieran", new LifePresenter(session).MiTuboChannel()!.Videos[0].Title);
        }

        [Fact]
        public void SiPasaLaSemanaConElDirectoAbierto_SeCierraSolo()
        {
            LifeSession session = WithChannel();
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session));
            session.NextMiTuboLive();
            Weeks(session, 1);
            Assert.Null(Studio(session).Live);
            Assert.Single(Studio(session).Videos);
        }

        [Fact]
        public void Microfono_SeCompraConTuPlataYMejoraTusVideos()
        {
            LifeSession session = WithChannel();
            decimal price = MiTuboLiveRules.MicrophonePrice(session.World, session.Content, Player(session));
            Player(session).Move(session.World.Date, "movimiento.prueba", price - Player(session).Money);
            session.BuyMiTuboMicrophone();
            Assert.Equal(0, Player(session).Money);
            Assert.True(Studio(session).HasMicrophone);
            Assert.Throws<InvalidOperationException>(() => session.BuyMiTuboMicrophone());
        }

        [Fact]
        public void ElDirectoAMedias_SeGuardaYSigueIgual()
        {
            LifeSession session = Asking(MiTuboLiveRules.AskTroll, moderator: true);
            var one = new LifePresenter(session);
            string before = Describe(one.MiTuboLive()!);
            LifeSession loaded = LifeSession.Load(RepoPacks.Content, session.SaveToText());
            loaded.OwnedPacks.Add(MiTuboStudioRules.CreatorPack);
            Assert.Equal(before, Describe(new LifePresenter(loaded).MiTuboLive()!));

            foreach (LifeSession s in new[] { session, loaded })
            {
                s.AnswerMiTuboLive("humor");
                Watch(s);
            }

            Assert.Equal(Describe(new LifePresenter(session).MiTuboLive()!), Describe(new LifePresenter(loaded).MiTuboLive()!));
        }

        private static string Describe(MiTuboLiveView view) =>
            view.Title + view.Viewers + view.Time + view.GoalProgress + view.Peak + view.NewSubscribers + view.AskTitle + view.Moderator?.Name
            + string.Join("|", view.Lines.Select(l => l.Kind + l.Author + l.Text + l.Amount)) + string.Join("|", view.Answers.Select(a => a.Label));

        [Fact]
        public void TodosLosTextosDelDirecto_EstanEscritos()
        {
            LifeSession session = WithChannel();
            Loved(session);
            var presenter = new LifePresenter(session);
            foreach (MiTuboCategoryOptionView category in presenter.MiTuboLiveSetup()!.Categories)
            {
                Assert.DoesNotContain("mitubo.", presenter.MiTuboLiveSetup(category.Id)!.Title);
            }

            CanReceive(session);
            Assert.Equal(MiTuboLiveRules.Refusal.None, Start(session, MiTuboLiveRules.GoalMicrophone, MiTuboLiveRules.Moderators(session.World, Player(session))[0].Id));
            session.NextMiTuboLive();
            foreach (string action in MiTuboLiveRules.Actions.Where(a => MiTuboLiveRules.CanAct(session.World, session.Content, Player(session), a)).ToList())
            {
                session.ActMiTuboLive(action);
            }

            Watch(session);
            MiTuboLiveView view = presenter.MiTuboLive()!;
            Assert.All(view.Lines, l => Assert.DoesNotContain("mitubo.", l.Author + l.Text));
            Assert.All(view.Actions, a => Assert.DoesNotContain("mitubo.", a.Name + a.Note));
            Assert.All(view.Best, l => Assert.NotEmpty(l.Text));
            Assert.Equal("1 h 12", view.Time);

            LifeSession street = Asking(MiTuboLiveRules.AskStreet);
            MiTuboLiveView asking = new LifePresenter(street).MiTuboLive()!;
            Assert.All(asking.Answers, a => Assert.DoesNotContain("mitubo.", a.Icon + a.Label + a.Good + a.Bad));
            Assert.Single(asking.Answers, a => a.Recommended);
        }

        [Fact]
        public void MetaDeAportes_DiceSoloLoQueFalta()
        {
            LifeSession session = WithChannel();
            CanReceive(session, subscribers: 13);
            var life = new LifePresenter(session);

            MiTuboChoiceView goal = life.MiTuboLiveSetup()!.Goals.Single(g => g.Id == MiTuboLiveRules.GoalMicrophone);

            Assert.False(goal.Open);
            Assert.Contains(life.Text("ui.mitubo.vivo.aportes_falta.suscriptores", "500", "13"), goal.Note);
            Assert.DoesNotContain("videos", goal.Note);
            Assert.DoesNotContain("años", goal.Note);
        }
    }
}
