using System.Linq;
using MistakesLife.Core.Decisions;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>"Tu vida" por lugares (opción A del 16-12-2026): lo que puedes hacer este mes en cada lugar de tu vida.</summary>
    public class LifePlacesTests
    {
        private static LifeSession Played(ulong seed, int years)
        {
            var session = new LifeSession(RepoPacks.Content, seed);
            var decider = new AutoDecider(RepoPacks.Content);
            GameRandom random = new GameRandom(seed).Fork("decisiones");
            int target = years * GameDate.WeeksPerYear;
            while (session.World.Player.IsAlive && session.World.Player.AgeInWeeks(session.World.Date) < target)
            {
                PendingEvent? pending = session.Pending;
                if (pending != null)
                {
                    session.Choose(decider.Choose(session.World, pending, random));
                    continue;
                }

                session.Advance(4);
            }

            return session;
        }

        private static void AllWritten(LifePlacesView view)
        {
            Assert.All(view.Places, p =>
            {
                Assert.Contains(p.Id, LifePresenter.LifePlaceIds);
                Assert.DoesNotContain("ui.", p.Title);
                Assert.DoesNotContain("ui.", p.Line);
                Assert.NotEmpty(p.Rows);
            });
            Assert.All(view.Places.SelectMany(p => p.Rows), r =>
            {
                Assert.DoesNotContain("ui.", r.Verb);
                Assert.DoesNotContain("ui.", r.Line);
                Assert.DoesNotContain("accion.", r.Verb);
                Assert.Equal(r.IsLocked, r.Locked != null);
            });
        }

        [Fact]
        public void Guagua_PuedeCuidarse_YLaPegaVaAlFinalConCandadoQueDiceDesdeCuando()
        {
            LifePlacesView view = new LifePresenter(new LifeSession(RepoPacks.Content, 3)).LifePlaces();

            AllWritten(view);
            Assert.Equal("cuidarte", view.Places[0].Id);
            Assert.Contains(view.Places[0].Rows, r => r.Kind == LifeDoView.DoorKind && r.Id == "salud");
            LifePlaceView work = view.Places.Single(p => p.Id == "pega");
            Assert.True(work.AllLocked);
            Assert.Contains("15", work.Rows[0].Locked);
            int firstLocked = view.Places.ToList().FindIndex(p => p.AllLocked);
            Assert.All(view.Places.Skip(firstLocked), p => Assert.True(p.AllLocked));
        }

        [Fact]
        public void Adulto_VeAccionesConCostoYVeces_YPuertasAlTrabajo()
        {
            LifeSession session = Played(7, 30);
            Assert.True(session.World.Player.IsAlive);
            LifePlacesView view = new LifePresenter(session).LifePlaces();

            AllWritten(view);
            Assert.NotNull(view.FreeTime);
            Assert.False(view.Places.Single(p => p.Id == "pega").AllLocked);
            LifeDoView[] doable = view.Places.SelectMany(p => p.Rows).Where(r => r.Kind == LifeDoView.ActionKind || r.Kind == LifeDoView.PlaceKind).ToArray();
            Assert.NotEmpty(doable);
            Assert.All(doable, r =>
            {
                Assert.True(r.FreeTimeCost > 0);
                Assert.False(string.IsNullOrEmpty(r.Price));
            });
            Assert.Contains(doable, r => r.Times != null);
            Assert.Equal(view.Places.Sum(p => p.Badge), view.Badge);
        }

        [Fact]
        public void HacerUnaAccion_SubeSusVecesDelMes()
        {
            // La primera de varias vidas de 30 años que tenga una acción que se cuenta y le alcance la plata.
            LifePresenter? presenter = null;
            LifeDoView? rest = null;
            foreach (ulong seed in new ulong[] { 7, 8, 9, 10, 11 })
            {
                presenter = new LifePresenter(Played(seed, 30));
                rest = presenter.LifePlaces().Places.SelectMany(p => p.Rows)
                    .FirstOrDefault(r => r.Kind == LifeDoView.ActionKind && r.Times != null && r.CanAfford);
                if (rest != null)
                {
                    break;
                }
            }

            Assert.NotNull(rest);
            string before = rest!.Times!;

            presenter!.DoAction(rest.Id, rest.PersonId);

            LifeDoView? after = presenter.LifePlaces().Places.SelectMany(p => p.Rows).FirstOrDefault(r => r.Id == rest.Id && r.PersonId == rest.PersonId);
            Assert.True(after == null || after.Times != before);
        }
    }
}
