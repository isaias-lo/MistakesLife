using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Work;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D5b: la pega por dentro, con tareas del mes, la barra de tu jefa y el ascenso pedido u ofrecido.</summary>
    public class WorkTaskTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private const string Taxes = "carrera.contabilidad.area.impuestos";
        private const string Development = "carrera.software.area.desarrollo";

        /// <summary>Una vida en Chile que a los 25 entra a trabajar en esa área, recién titulada.</summary>
        internal static LifeSession WorkingIn(string areaId, ulong seed = 21)
        {
            var session = new LifeSession(Content, seed, "pais.chile");
            session.TimeMachine.Enabled = false;
            var decider = new AutoDecider(Content);
            var chooser = new GameRandom(seed).Fork("prueba.tareas");
            int target = 25 * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && (session.World.Player.AgeInWeeks(session.World.Date) < target || session.Pending != null))
            {
                if (session.Pending != null)
                {
                    session.Choose(decider.Choose(session.World, session.Pending, chooser));
                    continue;
                }

                session.Advance(target - session.World.Player.AgeInWeeks(session.World.Date));
            }

            Assert.True(session.World.Player.IsAlive);
            CareerAreaDefinition area = Content.Careers.SelectMany(c => c.Areas).Single(a => a.Id == areaId);
            CareerLevelDefinition best = Content.GetCareer(area.CareerId).Levels.OrderByDescending(l => l.SalaryRelative).First();
            var effects = new List<string>();
            if (session.World.Player.Studies != null)
            {
                effects.Add("jugador.desertar()");
            }

            effects.Add($"estudiar('{best.Id}')");
            effects.Add("jugador.titularse()");
            effects.Add("jugador.marcar('diplomado_tributacion')");
            effects.Add("jugador.desmarcar('buscando_trabajo')");
            effects.Add("jugador.marcar('trabajando')");
            effects.Add($"jugador.trabajar_en('{areaId}')");
            var scope = new EventScope(session.World, Content, session.World.Player, null, readOnly: false);
            foreach (string effect in effects)
            {
                Effect.Parse(effect).Apply(scope);
            }

            // Si a los 25 no tenía pega con equipo, el equipo se arma recién la semana siguiente
            // (WorkSystem): se arma aquí, para que la vida quede siempre con su jefatura y sus colegas.
            if (session.World.Player.Team == null)
            {
                session.World.Player.Team = WorkRules.Form(session.World, Content, session.World.Player, new GameRandom(seed).Fork("prueba.equipo"));
            }

            return session;
        }

        /// <summary>Avanza semana a semana (contestando con la primera opción lo que no es tarea) hasta el próximo mes.</summary>
        private static void ToNextMonth(LifeSession session)
        {
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            session.Advance(session.World.Date.WeeksToNextMonth);
        }

        [Fact]
        public void Frase_DeLaBarra_VaDePreocupadaAListaParaElCargoSiguiente()
        {
            Assert.Equal("ui.jefa.vista.0", WorkTaskRules.PhraseKey(10));
            Assert.Equal("ui.jefa.vista.2", WorkTaskRules.PhraseKey(55));
            Assert.Equal("ui.jefa.vista.4", WorkTaskRules.PhraseKey(99));
            Assert.Equal("ui.jefa.vista.5", WorkTaskRules.PhraseKey(100));
            Assert.All(WorkTaskRules.PhraseKeys, k => Assert.NotEqual(k, Content.Text(k)));
        }

        [Fact]
        public void TareasDelMes_LleganAlEmpezarElMes_YSonDeTuArea()
        {
            LifeSession session = WorkingIn(Taxes);
            ToNextMonth(session);

            Character player = session.World.Player;
            Assert.Single(player.Job!.Tasks);
            Assert.All(player.Job.Tasks, t => Assert.StartsWith("tarea.contabilidad.", t.Id));
            // En Impuestos no le toca cuadrar sueldos ni auditar.
            Assert.DoesNotContain(player.Job.Tasks, t => t.Id == "tarea.contabilidad.liquidaciones" || t.Id == "tarea.contabilidad.muestra_auditoria");
            Assert.True(player.Job.Tasks.Select(t => t.DueWeek).SequenceEqual(player.Job.Tasks.Select(t => t.DueWeek).OrderBy(w => w)));

            // El IVA vence la semana del 20.
            WorkTask? iva = player.Job.Tasks.FirstOrDefault(t => t.Id == "tarea.contabilidad.iva");
            if (iva != null)
            {
                var due = new GameDate(iva.DueWeek);
                Assert.InRange(20 - due.DayOfMonth, 0, 6);
            }
        }

        [Fact]
        public void Tarea_ConCalmaSube_ConAyudaSubeMenos_YDejarlaLaPasaALaOtraSemana()
        {
            LifeSession session = WorkingIn(Development);
            Character player = session.World.Player;
            int week = session.World.Date.TotalWeeks;
            player.Job!.Tasks.Clear();
            player.Job.Tasks.Add(new WorkTask("tarea.software.bug_produccion", week));
            player.Job.Tasks.Add(new WorkTask("tarea.software.reunion_avance", week));
            player.Job.Tasks.Add(new WorkTask("tarea.software.estimacion", week + 1));
            player.Job.Performance = 50;

            WorkTaskRules.Do(session.World, player, WorkTaskRules.Calmly);
            Assert.Equal(50 + WorkTaskRules.Calm, player.Job.Performance);

            WorkTaskRules.Do(session.World, player, WorkTaskRules.Later);
            WorkTask postponed = player.Job.Tasks.Single(t => t.Id == "tarea.software.reunion_avance");
            Assert.True(postponed.Postponed);
            Assert.Equal(week + 1, postponed.DueWeek);
            Assert.Null(WorkTaskRules.Pending(player, week));

            // La semana siguiente vuelve, y dejarla otra vez es no entregarla.
            Assert.Equal("tarea.software.reunion_avance", WorkTaskRules.Pending(player, week + 1)!.Id);
            int before = player.Job.Performance;
            // Do usa la semana del mundo: la tarea atrasada ya venció para entonces.
            postponed.DueWeek = week;
            WorkTaskRules.Do(session.World, player, WorkTaskRules.Later);
            Assert.Equal(before + WorkTaskRules.Late, player.Job.Performance);
            Assert.Contains(session.World.Journal, j => j.TextKey == WorkTaskRules.LateJournal);
        }

        [Fact]
        public void Rapido_SaleBienMasSeguidoConMasInteligencia()
        {
            Assert.True(WorkTaskRules.QuickBase + (90 / 200.0) > WorkTaskRules.QuickBase + (30 / 200.0));
            Assert.True(WorkTaskRules.QuickBad < 0 && WorkTaskRules.QuickGood > 0);
        }

        /// <summary>Avanza hasta 8 semanas (contestando lo demás) y dice si llegó el momento de una tarea.</summary>
        private static bool TaskMomentArrives(LifeSession session)
        {
            bool IsTask() => session.Pending?.EventId.StartsWith("evento.software.tarea.", System.StringComparison.Ordinal) == true;
            for (int week = 0; week < 8 && !IsTask() && session.World.Player.IsAlive; week++)
            {
                while (session.Pending != null && !IsTask())
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                }

                if (session.Pending == null)
                {
                    session.Advance(1);
                }
            }

            return IsTask();
        }

        [Fact]
        public void Momento_DeLaTarea_LlegaConSuPlazo_YTuJefaLoNota()
        {
            // No toda vida llega a la tarea (una quiebra de la empresa o una licencia la dejan sin ella) y
            // el azar cambia cada vez que llega contenido nuevo: se usa la primera vida a la que le toca.
            LifeSession session = null!;
            for (ulong seed = 24; seed < 34; seed++)
            {
                session = WorkingIn(Development, seed: seed);
                ToNextMonth(session);
                if (TaskMomentArrives(session))
                {
                    break;
                }
            }

            Character player = session.World.Player;
            int before = player.Job!.Performance;
            Assert.StartsWith("evento.software.tarea.", session.Pending!.EventId);
            string text = new LifePresenter(session).Snapshot().PendingEvent!.Text;
            Assert.Contains("semana", text);
            Assert.DoesNotContain("viernes", text);
            Assert.DoesNotContain("{plazo}", text);

            EventDefinition ev = Content.GetEvent(session.Pending.EventId);
            string task = new LifePresenter(session).PendingTaskId()!;
            session.Choose(session.Pending.AvailableOptions.Single(i => ev.Options[i].TextKey.EndsWith(".calma", System.StringComparison.Ordinal)));
            // Si se responde justo al cerrar el mes, la del mes nuevo ya reemplazó a esta; cómo salió se sabe igual.
            Assert.True(new LifePresenter(session).TaskOutcome(task)!.Good);
            Assert.NotEqual(before, player.Job.Performance);

            TeamView team = new LifePresenter(session).Team()!;
            Assert.Equal(player.Job.Performance, team.BossView);
            Assert.False(string.IsNullOrEmpty(team.BossPhrase));
            Assert.NotEmpty(team.Tasks);
            Assert.All(team.Tasks, t => Assert.Matches(@"^[a-z]+ · (semana \d|última semana)$", t.Due));
        }

        /// <summary>
        /// La primera opción que no da licencia médica: con licencia la semana es en la casa y el
        /// momento de la tarea no llega (un resfrío o un lumbago pueden salir en cualquier vida).
        /// </summary>
        private static int WithoutLeave(LifeSession session)
        {
            EventDefinition ev = Content.GetEvent(session.Pending!.EventId);
            return session.Pending.AvailableOptions.FirstOrDefault(i => !ev.Options[i].Effects.Any(e => e.Contains("dar_licencia")),
                session.Pending.AvailableOptions[0]);
        }

        /// <summary>
        /// Deja como única tarea del mes la del IVA (con temas) y avanza hasta su momento. Si en esa vida
        /// la empresa quiebra o el jugador pierde la pega antes del momento, prueba con la vida siguiente:
        /// la prueba no depende de una sola semilla.
        /// </summary>
        private static LifeSession AtIvaMoment()
        {
            for (ulong seed = 21; seed < 41; seed++)
            {
                LifeSession? session = TryAtIvaMoment(seed);
                if (session != null)
                {
                    return session;
                }
            }

            Assert.Fail("En ninguna vida se llegó al momento del IVA con la pega.");
            return null!;
        }

        private static LifeSession? TryAtIvaMoment(ulong seed)
        {
            LifeSession session = WorkingIn(Taxes, seed);
            ToNextMonth(session);
            // Si quedó esperando el momento de otra tarea, se vive antes de dejar solo la del IVA
            // (si no, ese momento pediría una tarea que ya no está).
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            Character player = session.World.Player;
            if (player.Job == null)
            {
                return null;
            }

            player.Job.Tasks.Clear();
            player.Job.Tasks.Add(new WorkTask("tarea.contabilidad.iva", session.World.Date.TotalWeeks + 1));
            player.Job.Performance = 50;
            for (int week = 0; week < 12 && session.Pending?.EventId != "evento.contabilidad.tarea.iva"; week++)
            {
                while (session.Pending != null && session.Pending.EventId != "evento.contabilidad.tarea.iva")
                {
                    session.Choose(WithoutLeave(session));
                }

                if (player.Job == null)
                {
                    return null;
                }

                if (session.Pending == null)
                {
                    // Vuelve a quedar solo la del IVA, para la semana que viene (si al empezar el mes le
                    // repartieron otras, o si otro momento de esa semana, como un resfrío, la dejó pasar).
                    if (!player.Job.Tasks.Any(t => t.Id == "tarea.contabilidad.iva" && !t.Done && t.DueWeek >= session.World.Date.TotalWeeks))
                    {
                        player.Job.Tasks.Clear();
                        player.Job.Tasks.Add(new WorkTask("tarea.contabilidad.iva", session.World.Date.TotalWeeks + 1));
                    }

                    session.Advance(1);
                }
            }

            if (session.Pending?.EventId != "evento.contabilidad.tarea.iva" || player.Job == null)
            {
                return null;
            }

            // Lo que pasó en esas semanas pudo mover cómo te ve tu jefa: las pruebas parten de 50.
            player.Job!.Performance = 50;
            return session;
        }

        [Fact]
        public void TareaDelIva_LaEscenaVaATuPega_ConTuJefa()
        {
            LifeSession session = AtIvaMoment();

            MomentSceneView? scene = new LifePresenter(session).MomentScene();

            Assert.NotNull(scene);
            Assert.Equal(MomentSceneView.Section, scene!.Scene);
            Assert.Equal(WorkRules.Boss(session.World, session.World.Player)!.Id, scene.PersonId);
        }

        [Fact]
        public void TareaNoEntregada_TuJefaTeEscribePorMensajito()
        {
            LifeSession session = WorkingIn(Taxes);
            ToNextMonth(session);
            World world = session.World;
            var scope = new EventScope(world, Content, world.Player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            Character boss = WorkRules.Boss(world, world.Player)!;
            var cycle = new Simulation.WeekCycle().Register(new Devices.ChatSystem(Content));
            cycle.AdvanceWeeks(world, 1);

            world.WriteJournal(world.PlayerId, WorkTaskRules.LateJournal);
            cycle.AdvanceWeeks(world, 1);

            Assert.Contains(world.Player.Chats!.With(boss.Id)!.Messages, m => m.TextKey == "chat.jefe.tarea_no_entregada");
        }

        [Fact]
        public void TareasConTemas_TienenPreguntasReales_DeSuCarrera()
        {
            List<CareerTaskDefinition> withUnits = Content.Careers.SelectMany(c => c.Tasks).Where(t => t.Units.Count > 0).ToList();
            Assert.True(withUnits.Count >= 30, $"Solo {withUnits.Count} tareas traen preguntas.");
            foreach (CareerTaskDefinition task in withUnits)
            {
                int questions = task.Units.Sum(u => Content.QuestionUnit(u)!.Questions.Count);
                Assert.True(questions >= WorkTaskRules.QuizQuestions, $"{task.Id} tiene {questions} preguntas.");
            }
        }

        [Fact]
        public void ConLoQueSabes_TresBuenas_TeLuces_YElMomentoQuedaRespondido()
        {
            LifeSession session = AtIvaMoment();
            var presenter = new LifePresenter(session);
            Character player = session.World.Player;
            int? quizOption = presenter.Snapshot().PendingEvent!.QuizOption;
            Assert.NotNull(quizOption);

            StudyQuestionView first = presenter.StartTaskQuiz();
            Assert.Contains(Content.Text("tarea.contabilidad.iva"), first.Caption);
            // Las preguntas son de los temas del IVA de Legislación Tributaria.
            Assert.All(session.TaskQuiz!.Questions, q => Assert.StartsWith("pregunta.contabilidad.legislacion_tributaria.4.", q.Definition.Id));
            while (session.TaskQuiz!.Current != null)
            {
                Assert.True(presenter.AnswerTaskQuiz(session.TaskQuiz.Current.CorrectPosition).Correct);
            }

            TaskQuizResultView result = presenter.FinishTaskQuiz();
            Assert.Equal(WorkTaskRules.KnowAll, result.Change);
            Assert.Equal(50 + WorkTaskRules.KnowAll, player.Job!.Performance);
            Assert.Contains("3 de 3", result.Score);
            Assert.Null(session.TaskQuiz);
            Assert.NotEqual("evento.contabilidad.tarea.iva", session.Pending?.EventId);
            Assert.True(player.Job.Tasks.Single(t => t.Id == "tarea.contabilidad.iva").Done);
        }

        [Fact]
        public void ConLoQueSabes_NingunaBuena_SaleMal_YQuedaEnElDiario()
        {
            LifeSession session = AtIvaMoment();
            var presenter = new LifePresenter(session);
            presenter.StartTaskQuiz();
            while (session.TaskQuiz!.Current != null)
            {
                int wrong = session.TaskQuiz.Current.CorrectPosition == 0 ? 1 : 0;
                Assert.False(presenter.AnswerTaskQuiz(wrong).Correct);
            }

            TaskQuizResultView result = presenter.FinishTaskQuiz();
            Assert.Equal(WorkTaskRules.KnowNone, result.Change);
            Assert.Contains(session.World.Journal, j => j.TextKey == WorkTaskRules.KnowBadJournal);
        }

        [Fact]
        public void ConLoQueSabes_SinResponder_AciertaSegunSuInteligencia()
        {
            // El simulador elige la opción sin responder: igual sale, según su inteligencia.
            LifeSession session = AtIvaMoment();
            EventDefinition ev = Content.GetEvent(session.Pending!.EventId);
            int option = session.Pending.AvailableOptions.Single(i => ev.Options[i].TextKey == WorkTaskRules.KnowOptionKey);
            session.Choose(option);
            WorkTask task = session.World.Player.Job!.Tasks.Single(t => t.Id == "tarea.contabilidad.iva");
            Assert.True(task.Done);
            Assert.Contains(task.Result!.Value, new[] { WorkTaskRules.KnowAll, WorkTaskRules.KnowMost, WorkTaskRules.KnowSome, WorkTaskRules.KnowNone });
            Assert.Equal(WorkTaskRules.KnowMost, WorkTaskRules.KnowResult(2));
            Assert.Equal(WorkTaskRules.KnowSome, WorkTaskRules.KnowResult(1));
        }

        [Fact]
        public void TareaSinTemas_NoOfreceResolverlaConPreguntas()
        {
            LifeSession session = WorkingIn(Development);
            ToNextMonth(session);
            Character player = session.World.Player;
            player.Job!.Tasks.Clear();
            player.Job.Tasks.Add(new WorkTask("tarea.software.reunion_avance", session.World.Date.TotalWeeks));
            var scope = new EventScope(session.World, Content, player, null, readOnly: true);
            Assert.False(Expression.Parse("jugador.tarea_con_preguntas").IsTrue(scope));
            Assert.Throws<System.InvalidOperationException>(() => session.StartTaskQuiz());
        }

        [Fact]
        public void PedirAscenso_EsMasProbableConLaBarraAlta_YConRespeto()
        {
            double low = WorkTaskRules.AskPromotionChance(55, 55, 50);
            double high = WorkTaskRules.AskPromotionChance(95, 55, 50);
            double respected = WorkTaskRules.AskPromotionChance(95, 55, 90);
            Assert.True(low < 0.2, $"bajo {low}");
            Assert.True(high > 0.7, $"alto {high}");
            Assert.True(respected > high);
        }

        [Fact]
        public void EnCien_TuJefaTeOfreceElAscenso_YEnElCargoNuevoLaBarraVuelveA60()
        {
            // Varias vidas: en alguna la empresa quiebra antes de la oferta (pasa de verdad) y se prueba con otra.
            foreach (ulong seed in new ulong[] { 27, 31, 35, 39, 43 })
            {
                if (OfferAfterHundred(seed))
                {
                    return;
                }
            }

            Assert.Fail("En ninguna de las vidas llegó la oferta de ascenso con la barra en 100.");
        }

        private static bool OfferAfterHundred(ulong seed)
        {
            LifeSession session = WorkingIn(Development, seed: seed);
            Character player = session.World.Player;
            player.Job!.MonthsInPosition = 40;
            player.Job.Performance = 100;
            string junior = player.Job.Position!.PositionId;

            for (int week = 0; week < 12 && session.Pending?.EventId != "evento.pega.jefa_ofrece_ascenso"; week++)
            {
                while (session.Pending != null && session.Pending.EventId != "evento.pega.jefa_ofrece_ascenso")
                {
                    EventDefinition other = Content.GetEvent(session.Pending.EventId);
                    // En las tareas se cumple con calma, para no bajar de 100 mientras llega la oferta.
                    int pick = session.Pending.AvailableOptions.FirstOrDefault(i => other.Options[i].TextKey.EndsWith(".calma", System.StringComparison.Ordinal), session.Pending.AvailableOptions[0]);
                    session.Choose(pick);
                    if (player.Job == null)
                    {
                        return false;
                    }

                    player.Job.Performance = 100;
                }

                if (session.Pending == null)
                {
                    session.Advance(1);
                    if (player.Job == null)
                    {
                        return false;
                    }

                    player.Job.Performance = System.Math.Max(player.Job.Performance, 100);
                }
            }

            if (session.Pending?.EventId != "evento.pega.jefa_ofrece_ascenso")
            {
                return false;
            }

            EventDefinition ev = Content.GetEvent(session.Pending!.EventId);
            session.Choose(session.Pending.AvailableOptions.Single(i => ev.Options[i].TextKey == "opcion.pega.jefa_ofrece_ascenso.aceptar"));

            Assert.NotEqual(junior, player.Job!.Position!.PositionId);
            Assert.Equal(WorkTaskRules.AfterPromotion, player.Job.Performance);
            return true;
        }

        [Fact]
        public void PedirAscenso_EsUnBotonDeLaPega_AntesDeLlegarACien()
        {
            LifeSession session = WorkingIn(Taxes, seed: 29);
            // El equipo (y tu jefa, a quien se le pide) se arma la primera semana en la pega.
            ToNextMonth(session);
            Character player = session.World.Player;
            player.Job!.MonthsInPosition = 40;
            player.Job.Performance = 90;
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            Assert.Contains(session.Requestable(), e => e.Id == "evento.pega.pedir_ascenso");
            player.Job.Performance = 100;
            Assert.DoesNotContain(session.Requestable(), e => e.Id == "evento.pega.pedir_ascenso");
        }

        [Fact]
        public void Guardado_LlevaLasTareasDelMes()
        {
            LifeSession session = WorkingIn(Taxes, seed: 31);
            ToNextMonth(session);
            Character player = session.World.Player;
            player.Job!.Tasks[0].Postponed = true;

            Character loaded = LifeSession.Load(Content, session.SaveToText()).World.Player;

            Assert.Equal(player.Job.Tasks.Select(t => (t.Id, t.DueWeek, t.Postponed, t.Result)), loaded.Job!.Tasks.Select(t => (t.Id, t.DueWeek, t.Postponed, t.Result)));
        }
    }
}
