using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>Hacer cosas con el tiempo parado, con las tardes libres del mes (D3 en docs/roadmap.md).</summary>
    public class FreeTimeActionsTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        private static void Run(LifeSession session, string effect) =>
            Effect.Parse(effect).Apply(new EventScope(session.World, session.Content, session.World.Player, null, readOnly: false));

        /// <summary>
        /// Una vida de esa edad sin pega, sin estudios y viviendo con su familia, a la que le quedan
        /// <paramref name="free"/> tiempos libres este mes (el resto ya lo usó).
        /// </summary>
        private static LifeSession Life(int age, int free)
        {
            var session = new LifeSession(Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            new WeekCycle().AdvanceWeeks(session.World, age * GameDate.WeeksPerYear);
            var routine = new Routine("libre");
            for (int day = 0; day < Routine.Days; day++)
            {
                routine.Set(day, RoutineBlock.Afternoon, "actividad.deporte");
                routine.Set(day, RoutineBlock.Night, day < free ? "actividad.tele" : "actividad.dormir_temprano");
            }

            Character player = session.World.Player;
            player.Routine = routine;
            player.Stats.Energy = 50;
            player.Job = null;
            player.Studies = null;
            player.ClearFlag(Economy.HousingRules.LivesOnOwnFlag);
            int total = FreeTimeRules.Total(session.World, Content, player);
            Assert.True(total >= free, $"la vida de prueba tiene {total} tiempos libres, menos que {free}.");
            player.FreeTime = new FreeTime(FreeTimeRules.MonthKey(session.World.Date)) { Used = total - free };
            return session;
        }

        private static Character Player(LifeSession session) => session.World.Player;

        private static Character NewFriend(LifeSession session)
        {
            Run(session, "jugador.conocer('amistad')");
            return RelationshipRules.WithBond(session.World, Player(session), RelationshipBond.Friend).OrderBy(c => c.Id).Last();
        }

        [Fact]
        public void TiempoLibre_SaleDeTuVida_LaPegaYLaCasaSeLlevanYLoQuePagasDevuelve()
        {
            LifeSession session = Life(30, free: 3);
            Character player = Player(session);
            FreeTimeDefinition rules = Content.GetCountry("pais.chile").FreeTime!;
            player.Job = null;
            player.Studies = null;
            player.ClearFlag(Economy.HousingRules.LivesOnOwnFlag);
            int alone = FreeTimeRules.Breakdown(session.World, Content, player).Raw;

            Run(session, "jugador.trabajar(sueldo_minimo())");
            FreeTimeBreakdown working = FreeTimeRules.Breakdown(session.World, Content, player);
            Assert.Contains(working.Takes, t => t.Key == "tiempo.pega" && t.Amount < 0);
            Assert.True(working.Raw < alone);

            player.SetFlag(Economy.HousingRules.LivesOnOwnFlag);
            FreeTimeBreakdown home = FreeTimeRules.Breakdown(session.World, Content, player);
            Assert.Contains(home.Takes, t => t.Key == "tiempo.casa");
            Assert.True(home.Raw < working.Raw);

            // Pagar ayuda en la casa devuelve tiempo, nunca más que el tope.
            Run(session, "jugador.contratar('servicio.ayuda_casa.media_jornada')");
            FreeTimeBreakdown helped = FreeTimeRules.Breakdown(session.World, Content, player);
            FreeTimeLine help = Assert.Single(helped.Gives);
            Assert.Equal("servicio.ayuda_casa", help.ServiceId);
            Assert.Equal(home.Raw + 3, helped.Raw);
            Assert.InRange(helped.Total, rules.Min, rules.Max);

            player.Routine = null;
            Assert.Equal(0, FreeTimeRules.Total(session.World, Content, player));
        }

        [Fact]
        public void Descansar_GastaUnaTarde_YLaEnergiaSubeAlTiro()
        {
            LifeSession session = Life(20, free: 3);
            var changes = session.DoAction("accion.descansar", null).Changes;

            Assert.Equal(56, Player(session).Stats.Energy);
            Assert.Equal("energia", Assert.Single(changes).Key);
            Assert.Equal(2, FreeTimeRules.Left(session.World, Content, Player(session)));
        }

        [Fact]
        public void SinTardesLibres_SeVe_PeroNoSePuede()
        {
            LifeSession session = Life(20, free: 0);
            var life = new LifePresenter(session);

            DoableActionView rest = life.Actions("salud").First(a => a.Id == "accion.descansar");
            Assert.False(rest.CanAfford);
            Assert.Throws<System.InvalidOperationException>(() => session.DoAction("accion.descansar", null));
            Assert.Equal(50, Player(session).Stats.Energy);
        }

        [Fact]
        public void CadaAccion_TieneSusVecesAlMes_YElMesQueVieneVuelve()
        {
            LifeSession session = Life(20, free: 7);
            session.DoAction("accion.descansar", null);
            session.DoAction("accion.descansar", null);
            Assert.DoesNotContain(new LifePresenter(session).Actions("salud"), a => a.Id == "accion.descansar");

            new WeekCycle().AdvanceWeeks(session.World, session.World.Date.WeeksToNextMonth);
            Assert.Contains(new LifePresenter(session).Actions("salud"), a => a.Id == "accion.descansar");
            Assert.Equal(FreeTimeRules.Total(session.World, Content, Player(session)), FreeTimeRules.Left(session.World, Content, Player(session)));
        }

        [Fact]
        public void JuntarseConUnAmigo_ElCarinoSubeDeLosDosLados_UnaVezAlMesConCadaUno()
        {
            LifeSession session = Life(20, free: 4);
            Character friend = NewFriend(session);
            int theirs = RelationshipRules.Feelings(session.World, friend, Player(session)).Affection;
            int mine = RelationshipRules.Feelings(session.World, Player(session), friend).Affection;
            int happiness = Player(session).Stats.Happiness;

            ActionResultView result = new LifePresenter(session).DoAction("accion.juntarse_amigo", friend.Id);

            Assert.Equal(theirs + 3, RelationshipRules.Feelings(session.World, friend, Player(session)).Affection);
            Assert.Equal(mine + 3, RelationshipRules.Feelings(session.World, Player(session), friend).Affection);
            Assert.True(Player(session).Stats.Happiness > happiness);
            Assert.Contains(friend.FirstName, result.Title);
            Assert.Contains(friend.FirstName, result.Text);
            Assert.Contains(result.Changes, c => c.Label.Contains(friend.FirstName) && c.IsGood);
            Assert.Contains(result.Changes, c => c.Label.StartsWith("Energía", System.StringComparison.Ordinal) && !c.IsGood);
            Assert.Equal(3, result.FreeTime.Left);
            Assert.DoesNotContain(new LifePresenter(session).Actions("gente"), a => a.PersonId == friend.Id && a.Id == "accion.juntarse_amigo");
        }

        [Fact]
        public void SinEnergia_LoBuenoRindeLaMitad_YElResultadoLoDice()
        {
            LifeSession session = Life(20, free: 4);
            Character friend = NewFriend(session);
            int theirs = RelationshipRules.Feelings(session.World, friend, Player(session)).Affection;
            Player(session).Stats.Energy = EnergyRules.TiredBelow - 10;

            ActionResultView result = new LifePresenter(session).DoAction("accion.juntarse_amigo", friend.Id);

            Assert.Equal(theirs + 1, RelationshipRules.Feelings(session.World, friend, Player(session)).Affection);
            Assert.Equal("Estabas sin energía: lo bueno te rindió la mitad.", result.TiredNote);
        }

        [Fact]
        public void ConEnergia_ElResultadoNoDiceNadaDelCansancio()
        {
            LifeSession session = Life(20, free: 3);
            Assert.Null(new LifePresenter(session).DoAction("accion.descansar", null).TiredNote);
        }

        [Fact]
        public void TuTiempoLibre_DiceDeDondeSale_EnQueSeFue_YComoGanarMas()
        {
            LifeSession session = Life(30, free: 3);
            Character player = Player(session);
            Run(session, "jugador.trabajar(sueldo_minimo())");
            player.SetFlag(Economy.HousingRules.LivesOnOwnFlag);
            int total = FreeTimeRules.Total(session.World, Content, player);
            player.FreeTime = new FreeTime(FreeTimeRules.MonthKey(session.World.Date)) { Used = 0 };
            session.DoAction("accion.descansar", null);

            FreeTimePlanView plan = new LifePresenter(session).FreeTimePlan()!;

            Assert.Equal(total - 1, plan.Left);
            Assert.Equal($"Te quedan {total - 1} de {total}", plan.Headline);
            Assert.Contains(plan.Takes, t => t.Label == "La pega" && t.AmountLabel.StartsWith("\u2212", System.StringComparison.Ordinal));
            Assert.Contains(plan.Takes, t => t.Label == "La casa");
            FreeTimeSpentView health = Assert.Single(plan.Spent);
            Assert.Equal("salud", health.Group);
            Assert.Equal(1, health.Amount);

            FreeTimeOfferView help = plan.Offers.Single(o => o.Item.Id == "servicio.ayuda_casa");
            Assert.Equal(3, help.GainOf("servicio.ayuda_casa.media_jornada"));
            Assert.Contains(plan.Offers, o => o.Item.Id == "servicio.compras");
        }

        [Fact]
        public void EstudiarParaLaPrueba_EnElColegioYaNoSale_PorqueTodosLosRamosTienenPreguntas()
        {
            var session = new LifeSession(Content, 3, "pais.chile");
            session.TimeMachine.Enabled = false;
            var decider = new AutoDecider(Content);
            var random = new GameRandom(3);
            while (Player(session).AgeInYears(session.World.Date) < 10 || Player(session).SchoolRecord?.TestPending != true)
            {
                Assert.True(Player(session).AgeInYears(session.World.Date) < 14, "no se anunció ninguna prueba entre los 10 y los 14 años.");
                if (session.Pending != null)
                {
                    session.Choose(decider.Choose(session.World, session.Pending, random));
                }
                else
                {
                    session.Advance(1);
                }
            }

            if (session.Pending != null)
            {
                session.Choose(decider.Choose(session.World, session.Pending, random));
            }

            // Desde D5a2 todos los ramos con prueba escrita del colegio tienen preguntas: la prueba
            // se prepara estudiando el ramo (ver StudyTests.EstudiarElRamoDeLaPrueba_LaDejaMasPreparada).
            Player(session).Routine = new Routine("libre");
            var life = new LifePresenter(session);
            Assert.DoesNotContain(life.Actions("estudios"), a => a.Id == "accion.estudiar_prueba");

            Assert.DoesNotContain(new LifePresenter(Life(20, free: 3)).Actions("estudios"), a => a.Id == "accion.estudiar_prueba");
        }

        [Fact]
        public void Contador_DiceCuantasQuedanYDeCuantas()
        {
            LifeSession session = Life(13, free: 5);
            session.DoAction("accion.deporte", null);
            FreeTimeView view = new LifePresenter(session).FreeTime()!;

            int total = FreeTimeRules.Total(session.World, Content, Player(session));
            Assert.Equal(4, view.Left);
            Assert.Equal(total, view.Total);
            Assert.Contains("4 tiempos libres en", view.Label);
            Assert.Equal($"tu vida te deja {total} este mes", view.Note);
        }

        [Fact]
        public void ConUnEventoEsperando_PrimeroSeDecide()
        {
            LifeSession session = Life(20, free: 3);
            var life = new LifePresenter(session);
            while (session.Pending == null)
            {
                session.Advance(4);
            }

            Assert.Empty(life.Actions("salud"));
            Assert.Throws<System.InvalidOperationException>(() => session.DoAction("accion.descansar", null));
        }

        [Fact]
        public void Guardado_RecuerdaLasTardesUsadasDelMes()
        {
            LifeSession session = Life(20, free: 3);
            session.DoAction("accion.descansar", null);

            LifeSession loaded = LifeSession.Load(Content, session.SaveToText());
            Assert.Equal(2, FreeTimeRules.Left(loaded.World, Content, loaded.World.Player));
            Assert.Equal(new[] { "accion.descansar" }, loaded.World.Player.FreeTime!.Done.ToArray());
        }

        [Fact]
        public void AccionMalArmada_SeDetecta()
        {
            var content = new ContentDatabase();
            content.AddActionsJson("pack.prueba", "acciones.json", @"[
              { ""id"": ""accion.a"", ""grupo"": ""cocina"", ""cambia"": { ""inteligencia"": 1 } },
              { ""id"": ""accion.b"", ""grupo"": ""salud"", ""cambia"": { ""carino"": 2 } },
              { ""id"": ""accion.c"", ""grupo"": ""salud"", ""cambia"": {} },
              { ""id"": ""accion.d"", ""grupo"": ""estudios"", ""cambia"": { ""preparar_prueba"": 1 } },
              { ""id"": ""hacer.e"", ""grupo"": ""salud"", ""cambia"": { ""suerte"": 2 } }
            ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());
            Assert.Contains(ex.Errors, e => e.Source.Contains("accion.a") && e.Message.Contains("grupo"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("accion.b") && e.Message.Contains("con quién"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("accion.c") && e.Message.Contains("cambiar algo"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("accion.d") && e.Message.Contains("prueba_anunciada"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("hacer.e") && e.Message.Contains("suerte"));
        }
    }
}
