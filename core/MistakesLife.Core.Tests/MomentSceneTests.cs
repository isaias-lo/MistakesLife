using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>D5c3: cuando un momento detiene el tiempo, la escena va al lugar donde pasa, con esa persona.</summary>
    public class MomentSceneTests
    {
        private static ContentDatabase Content => RepoPacks.Content;

        /// <summary>Lugares de momentos que todavía no tienen escena propia: la escena se queda donde estaba.</summary>
        private static readonly string[] WithoutScene =
        {
            "lugar.dinero", "lugar.casino", "lugar.local_paes", "lugar.negocio",
            // La sala de la comisión médica (D8-3a): su escena en Blender llega con las pantallas, en D8-3b.
            "lugar.comision_medica",
        };

        /// <summary>
        /// Lugares de momentos con su propia escena, que no es un lugar del barrio (la casa en venta
        /// que vas a ver y la sala de reuniones de la entrevista en persona, D15-3f; la sala del juzgado, D8-E2c-2).
        /// </summary>
        private static readonly string[] OwnScene = { MistakesLife.Core.Economy.HomeVisitRules.VisitPlace, MistakesLife.Core.Economy.JobMeetingRules.MeetingPlace, MistakesLife.Core.Economy.PaperworkRules.NotaryPlace, MistakesLife.Core.Economy.StockMeetingRules.MeetingPlace, MistakesLife.Core.Economy.ManagerSuccessionRules.InterviewPlace, MistakesLife.Core.Night.FraudRules.CourtPlace, MistakesLife.Core.Health.TherapyRules.Place, MistakesLife.Core.Life.ProposalRules.RegistryPlace };

        [Fact]
        public void TodoLugarDeMomento_TieneSuLugarEnElBarrio_OEstaEnLaListaSinEscena()
        {
            var missing = Content.Events
                .Where(e => e.Place != null && !WithoutScene.Contains(e.Place) && !OwnScene.Contains(e.Place) && Content.MapPlaceOfMoment(e.Place) == null)
                .Select(e => e.Id + " (" + e.Place + ")")
                .ToList();

            Assert.True(missing.Count == 0, "Momentos con un lugar que la escena no sabe mostrar: " + string.Join(", ", missing));
        }

        [Fact]
        public void LugaresDeMomentos_VanAlLugarDelBarrioQueCorresponde()
        {
            Assert.Equal("lugar.barrio.casa", Content.MapPlaceOfMoment("lugar.casa")!.Id);
            Assert.Equal("lugar.barrio.estudios", Content.MapPlaceOfMoment("lugar.sala")!.Id);
            Assert.Equal("lugar.barrio.estudios", Content.MapPlaceOfMoment("lugar.sala_u")!.Id);
            Assert.Equal("lugar.barrio.pega", Content.MapPlaceOfMoment("lugar.trabajo")!.Id);
            Assert.Equal("lugar.barrio.plaza", Content.MapPlaceOfMoment("lugar.plaza")!.Id);
            Assert.Equal("lugar.chile.fonda", Content.MapPlaceOfMoment("lugar.chile.fonda")!.Id);
            Assert.Null(Content.MapPlaceOfMoment("lugar.dinero"));
        }

        [Fact]
        public void Momento_LaEscenaVaAlLugarDondePasa_ConEsaPersona()
        {
            var session = new LifeSession(Content, 11, "pais.chile");
            session.TimeMachine.Enabled = false;
            var presenter = new LifePresenter(session);
            var seen = new HashSet<string>();
            int target = 30 * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target && seen.Count < 3)
            {
                PendingEvent? pending = session.Pending;
                if (pending == null)
                {
                    session.Advance(4);
                    continue;
                }

                EventDefinition definition = Content.GetEvent(pending.EventId);
                MomentSceneView? scene = presenter.MomentScene();
                MapPlaceDefinition? place = definition.Place == null ? null : Content.MapPlaceOfMoment(definition.Place);
                if (place == null)
                {
                    Assert.Null(scene);
                }
                else if (scene != null)
                {
                    seen.Add(scene.Scene);
                    Assert.StartsWith(presenter.Snapshot().PendingEvent!.Place!, scene.Caption);
                    var person = EventSystem.PersonOf(session.World, pending);
                    if (person != null && person.Id != session.World.PlayerId)
                    {
                        Assert.Equal(person.Id, scene.PersonId);
                        Assert.Contains(person.FirstName, scene.Caption);
                    }

                    switch (place.Open)
                    {
                        case MapPlaceDefinition.OpensHome:
                            Assert.Equal(MomentSceneView.Home, scene.Scene);
                            break;
                        case MapPlaceDefinition.OpensStudies:
                        case MapPlaceDefinition.OpensWork:
                            Assert.Equal(MomentSceneView.Section, scene.Scene);
                            Assert.NotNull(scene.Place);
                            break;
                        default:
                            Assert.Equal(MomentSceneView.Out, scene.Scene);
                            Assert.Equal(place.Shape, scene.Outing!.Shape);
                            Assert.Equal(scene.PersonId, scene.Outing.Companion?.Id);
                            break;
                    }
                }

                session.Choose(pending.AvailableOptions[0]);
            }

            Assert.Contains(MomentSceneView.Home, seen);
            Assert.Contains(MomentSceneView.Section, seen);
        }

        [Fact]
        public void CierreDelMes_LaEscenaQuedaEnElLugarDeLoQueMasMarco()
        {
            var session = new LifeSession(Content, 11, "pais.chile");
            session.TimeMachine.Enabled = false;
            var presenter = new LifePresenter(session);
            int checkedMonths = 0;
            for (int month = 0; month < 12 * 20 && checkedMonths < 5 && session.World.Player.IsAlive; month++)
            {
                int start = session.World.Date.TotalWeeks;
                session.Advance(4);
                while (session.Pending != null)
                {
                    session.Choose(session.Pending.AvailableOptions[0]);
                }

                int weeks = session.World.Date.TotalWeeks - start;
                var lived = session.World.EventHistory
                    .Where(r => r.CharacterId == session.World.PlayerId && r.Date.TotalWeeks > start)
                    .Select(r => Content.GetEvent(r.EventId))
                    .Where(d => d.Place != null && Content.MapPlaceOfMoment(d.Place) != null)
                    .ToList();
                MomentSceneView? scene = presenter.MonthScene(weeks);
                if (lived.Count == 0)
                {
                    Assert.Null(scene);
                    continue;
                }

                if (scene == null)
                {
                    continue; // el lugar no tiene escena ahora (por ejemplo, ya no vas a clases)
                }

                checkedMonths++;
                Assert.StartsWith("Lo que más marcó: ", scene.Caption);
                Assert.Contains(lived, d => scene.Caption.Contains(presenter.Text(d.Place!)));
            }

            Assert.True(checkedMonths > 0, "En 20 años ningún mes dejó la escena en el lugar de un momento.");
        }

        [Fact]
        public void CierreSinTiempo_NoCambiaLaEscena()
        {
            var session = new LifeSession(Content, 4, "pais.chile");
            Assert.Null(new LifePresenter(session).MonthScene(0));
        }

        [Fact]
        public void SinMomento_LaEscenaNoCambia()
        {
            var session = new LifeSession(Content, 4, "pais.chile");
            while (session.Pending != null)
            {
                session.Choose(session.Pending.AvailableOptions[0]);
            }

            Assert.Null(new LifePresenter(session).MomentScene());
        }
    }
}
